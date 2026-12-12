using UnityEngine;

/// <summary>
/// Buying upgrades and selling towers. The prices come from Resources/Balance/towers.json
/// (see <see cref="TowerCatalog"/>); the UI for them is <see cref="RadialMenu"/>.
/// </summary>
public static class TowerActions
{
    /// <summary>How much bigger a tower looks at each level, so upgrades are visible on the map.</summary>
    public static float ScaleForLevel(int level)
    {
        return 1f + 0.12f * Mathf.Max(0, level - 1);
    }

    static TowerCatalog Catalog
    {
        get { return GameManager.Instance == null ? null : GameManager.Instance.Towers; }
    }

    public static bool CanUpgrade(Tower tower)
    {
        return tower != null && tower.Level < tower.MaxLevel;
    }

    /// <summary>What the next level costs, or 0 if the tower is at its last level.</summary>
    public static int UpgradeCost(Tower tower)
    {
        if (!CanUpgrade(tower))
            return 0;

        var def = tower.Definition;
        return def == null ? 0 : def.UpgradeCostTo(tower.Level + 1);
    }

    /// <summary>Buys the next level. Returns false and spends nothing if it is maxed or unaffordable.</summary>
    public static bool TryUpgrade(Tower tower)
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || !CanUpgrade(tower))
            return false;

        int cost = UpgradeCost(tower);
        if (!gm.CanAfford(cost))
        {
            GoldDisplay.ShowNotice("Not enough gold");
            return false;
        }

        int level = tower.Level + 1;
        if (!gm.TrySpend(cost))
            return false;

        tower.ApplyLevel(level);
        tower.TotalSpent += cost;
        ApplyLevelScale(tower);
        GoldDisplay.ShowNotice(tower.name + " is now level " + tower.Level);
        return true;
    }

    /// <summary>Gold back for selling, a share of everything spent on the tower.</summary>
    public static int SellValue(Tower tower)
    {
        var catalog = Catalog;
        return tower == null || catalog == null ? 0 : catalog.SellValue(tower.TotalSpent);
    }

    /// <summary>
    /// Sells the tower on this base: pays the refund, frees the base and the hex slot, and
    /// destroys the tower with the projectiles it owns (in flight ones included, so none is
    /// left pointing at a tower that no longer exists).
    /// </summary>
    public static bool Sell(TowerBase towerBase)
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying || towerBase == null || !towerBase.HasTower)
            return false;

        var tower = towerBase.Tower;
        var root = towerBase.TowerRoot != null ? towerBase.TowerRoot : tower.gameObject;
        int refund = SellValue(tower);

        if (tower.ProjectilePool != null)
        {
            foreach (var projectile in tower.ProjectilePool.Items)
                if (projectile != null)
                    Object.Destroy(projectile);
            tower.ProjectilePool.Clear();
        }
        tower.LoadedProjectile = null;

        var snap = root.GetComponent<SnapToHexGrid>();
        if (snap != null && snap.hexSlot != null)
            snap.hexSlot.Contents.Remove(root);

        towerBase.ClearTower();
        Object.Destroy(root);

        gm.AddGold(refund);
        GoldDisplay.ShowNotice("Sold for " + refund + "g");
        return true;
    }

    /// <summary>Sizes the tower for its level, keeping its range collider true to Range.</summary>
    public static void ApplyLevelScale(Tower tower)
    {
        if (tower == null)
            return;

        var root = FindPrefabRoot(tower);
        root.localScale = Vector3.one * ScaleForLevel(tower.Level);
        tower.RefreshRangeCollider();
    }

    /// <summary>The instantiated root of the tower (the object carrying SnapToHexGrid), or its own transform.</summary>
    static Transform FindPrefabRoot(Tower tower)
    {
        var snap = tower.GetComponentInParent<SnapToHexGrid>();
        return snap != null ? snap.transform : tower.transform;
    }
}
