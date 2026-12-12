using UnityEngine;

/// <summary>A spot on the map where one tower can stand.</summary>
public class TowerBase : MonoBehaviour {

    public Transform SpawnPointTransform;

    /// <summary>The tower standing here, or null while the base is free.</summary>
    public Tower Tower { get; private set; }

    /// <summary>The tower's prefab root (what was instantiated), or null while the base is free.</summary>
    public GameObject TowerRoot { get; private set; }

    public bool HasTower { get { return Tower != null; } }

    public Vector3 Position { get { return SpawnPointTransform.position; } }

    /// <summary>Records the tower built here. Pass the instantiated root and its Tower component.</summary>
    public void SetTower(GameObject root, Tower tower)
    {
        TowerRoot = root;
        Tower = tower;
    }

    /// <summary>Frees the base (the caller destroys the tower).</summary>
    public void ClearTower()
    {
        TowerRoot = null;
        Tower = null;
    }
}
