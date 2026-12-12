using System.Linq;
using UnityEngine;

/// <summary>
/// Building towers: prices, prefab lookup and TryPlaceTower, which spends the gold and puts a
/// tower on a free base. The clicking is <see cref="RadialMenu"/>'s job.
/// </summary>
public class PlaceTower : MonoBehaviour {

    public GameObject TowerParentObject;

    public static GameObject TowerPrefab(string towerName)
    {
        return GameManager.Instance.Prefabs_Towers
            .SingleOrDefault(t => t.GetComponentInChildren<Tower>().name == towerName);
    }

    public static int TowerCost(string towerName)
    {
        return GameManager.Instance.Towers.Cost(towerName);
    }

    /// <summary>Places a tower on a free base if the player can afford it. Used by clicks and by tests.</summary>
    public bool TryPlaceTower(string towerName, TowerBase towerBase)
    {
        if (!GameManager.Instance.IsPlaying || towerBase == null || towerBase.HasTower)
            return false;

        var prefab = TowerPrefab(towerName);
        if (prefab == null)
            return false;

        int cost = TowerCost(towerName);
        if (!GameManager.Instance.TrySpend(cost))
        {
            GoldDisplay.ShowNotice("Not enough gold");
            return false;
        }

        GameObject go = Instantiate(prefab, towerBase.Position, Quaternion.identity);

        // Towers carry SnapToHexGrid, which needs the scene's grid (a prefab can't reference it).
        // Its Start then parents the tower under the grid's "Towers" folder.
        var grid = FindFirstObjectByType<HexGrid>();
        var snap = go.GetComponent<SnapToHexGrid>();
        if (grid != null && snap != null)
        {
            snap.grid = grid;
            var slot = grid.NearestHexSlot(go.transform.position);
            if (slot != null)
            {
                slot.Contents.Add(go);
                snap.hexSlot = slot;
            }
        }
        else if (TowerParentObject != null)
        {
            go.transform.parent = TowerParentObject.transform;
        }

        var tower = go.GetComponentInChildren<Tower>();
        if (tower != null)
            tower.TotalSpent = cost;
        towerBase.SetTower(go, tower);
        return true;
    }
}
