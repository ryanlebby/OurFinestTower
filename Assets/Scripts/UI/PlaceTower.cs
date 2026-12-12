using System.Linq;
using UnityEngine;

/// <summary>
/// Tower placement: a tower button calls EnterPlacementMode("Ballista"), then a left
/// click on a free tower base places it and spends its cost. Right click or Escape cancels.
/// </summary>
public class PlaceTower : MonoBehaviour {

    public GameObject TowerParentObject;

    private string pendingTower; // null when not placing
    private float rayDistance = 250f;

    public bool IsPlacing { get { return pendingTower != null; } }
    public string PendingTower { get { return pendingTower; } }

    private void Update()
    {
        if (!GameManager.Instance.IsPlaying)
        {
            pendingTower = null;
            return;
        }

        if (pendingTower == null)
            return;

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            pendingTower = null;
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            RaycastHit hit;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            LayerMask towerBases = 1 << LayerMask.NameToLayer("TowerBase");

            if (Physics.Raycast(ray, out hit, rayDistance, towerBases))
            {
                var towerBase = hit.collider.gameObject.GetComponent<TowerBase>();
                if (TryPlaceTower(pendingTower, towerBase))
                    pendingTower = null;
            }
        }
    }

    public void EnterPlacementMode(string towerName)
    {
        if (!GameManager.Instance.IsPlaying)
            return;

        if (TowerPrefab(towerName) == null)
        {
            Debug.LogError("PlaceTower: no tower prefab named " + towerName);
            return;
        }

        if (!GameManager.Instance.CanAfford(TowerCost(towerName)))
        {
            GoldDisplay.ShowNotice("Not enough gold");
            return;
        }

        pendingTower = towerName;
    }

    public static GameObject TowerPrefab(string towerName)
    {
        return GameManager.Instance.Prefabs_Towers
            .SingleOrDefault(t => t.GetComponentInChildren<Tower>().name == towerName);
    }

    public static int TowerCost(string towerName)
    {
        return GameManager.Instance.Economy.TowerCost(towerName);
    }

    /// <summary>Places a tower on a free base if the player can afford it. Used by clicks and by tests.</summary>
    public bool TryPlaceTower(string towerName, TowerBase towerBase)
    {
        if (!GameManager.Instance.IsPlaying || towerBase == null || towerBase.HasTower)
            return false;

        var prefab = TowerPrefab(towerName);
        if (prefab == null)
            return false;

        if (!GameManager.Instance.TrySpend(TowerCost(towerName)))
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

        towerBase.HasTower = true;
        return true;
    }
}
