using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// This will be the base class for all towers (I think).
// Some towers might work so differently that we'll need to revise.
public class Tower : MonoBehaviour {
    // "new": this serialized field (the tower type, e.g. "Ballista") hides Object.name on purpose.
    // Renaming it would lose the values saved in the tower prefabs.
    new public string name;
    public float AttackPower;
    public float AttackSpeed;
    public float Range;
    public GameObject ProjectilePrefab;
    public Transform ProjectileSpawnPoint;
    
    /// <summary>Upgrade level, 1-based. Stats come from the catalog entry for this level.</summary>
    public int Level { get; private set; }

    /// <summary>Everything paid for this tower (build plus upgrades); selling refunds a share of it.</summary>
    public int TotalSpent { get; set; }

    /// <summary>This tower's catalog entry, or null if towers.json does not list it.</summary>
    public TowerDef Definition
    {
        get
        {
            return GameManager.Instance == null || GameManager.Instance.Towers == null
                ? null
                : GameManager.Instance.Towers.Get(name);
        }
    }

    /// <summary>The highest level this tower can reach (1 when it is not in the catalog).</summary>
    public int MaxLevel
    {
        get
        {
            var def = Definition;
            return def == null || def.MaxLevel < 1 ? 1 : def.MaxLevel;
        }
    }

    public Unit TargetedEnemy { get; set; }
    public Projectile LoadedProjectile { get; set; }    
    public List<Unit> UnitsInRange { get; set; }
    public PoolList ProjectilePool { get; set; }
    public bool OnCooldown { get; set; }

    // START
    public void Start()
    {
        UnitsInRange = new List<Unit>();
        ProjectilePool = new PoolList();
        OnCooldown = false;

        TargetedEnemy = null;
        LoadedProjectile = null;

        ApplyLevel(Level < 1 ? 1 : Level);
        StartCoroutine("WaitForAttackCooldown");
    }

    /// <summary>
    /// Sets this tower's damage, rate of fire and range to the catalog values for the given level,
    /// and resizes the range collider. Returns false (and changes nothing but the collider) for a
    /// tower or level the catalog does not have, which keeps the prefab's own values working.
    /// </summary>
    public bool ApplyLevel(int level)
    {
        var def = Definition;
        var stats = def == null ? null : def.AtLevel(level);

        if (stats != null)
        {
            AttackPower = stats.power;
            AttackSpeed = stats.attackSpeed;
            Range = stats.range;
            Level = level;
        }
        else if (Level < 1)
        {
            Level = 1;
        }

        RefreshRangeCollider();
        return stats != null;
    }

    /// <summary>
    /// Sizes the range trigger so that it covers exactly <see cref="Range"/> world units, whatever
    /// scale the tower is drawn at (upgraded towers are drawn bigger).
    /// </summary>
    public void RefreshRangeCollider()
    {
        var collider = GetComponent<SphereCollider>();
        if (collider == null)
            return;

        float scale = Mathf.Abs(transform.lossyScale.x);
        collider.radius = scale > 0.0001f ? Range / scale : Range;
    }

    /// <summary>The range trigger's reach in world units (what units are actually detected at).</summary>
    public float WorldRange
    {
        get
        {
            var collider = GetComponent<SphereCollider>();
            return collider == null ? Range : collider.radius * Mathf.Abs(transform.lossyScale.x);
        }
    }

    // COLLISION - ENTER
    public void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Unit")
        {
            UnitsInRange.Add(other.GetComponent<Unit>());
        }
    }

    // COLLISION - EXIT
    public void OnTriggerExit(Collider other)
    {
        if (other.tag == "Unit")
        {
            UnitsInRange.Remove(other.GetComponent<Unit>());
        }
    }

    // Remove inactive or null units from list.
    public void RefreshUnitsInRange()
    {
        UnitsInRange = GameManager.Instance.ActiveUnits
            .Where(u => u.gameObject.activeSelf && Vector3.Distance(transform.position, u.transform.position) <= Range)
            .ToList();
    }

    // If Target is no longer active or is out 
    // of range, Target = null.
    public void ValidateTarget()
    {
        if (TargetedEnemy != null)
        {
            if (!TargetedEnemy.gameObject.activeSelf || Vector3.Distance(transform.position, TargetedEnemy.transform.position) >= Range)
            {
                TargetedEnemy = null;
            }
        }        
    }

    public void AcquireTarget()
    {
        // Remove inactive or null units from UnitsInRange.
        RefreshUnitsInRange();
        
        if (UnitsInRange.Count == 0)
            TargetedEnemy = null;

        else
        {
            // Order by distance from tower and take the first entry
            var nearestUnit = UnitsInRange
                .Where(u => u.gameObject.activeSelf)
                .OrderBy(u => Vector3.Distance(transform.position, u.transform.position))
                .FirstOrDefault();

            TargetedEnemy = nearestUnit;
        }        
    }

    public void LoadProjectile()
    {
        Projectile projectile;
        GameObject go = ProjectilePool.GetNextAvailable();

        // Use existing projectile instance if one is available.
        if (go != null)
        {
            go.transform.position = ProjectileSpawnPoint.position;
            go.transform.rotation = transform.rotation;
            go.transform.parent = transform;
            projectile = go.GetComponent<Projectile>();            
            go.SetActive(true);
            projectile.ResetForReuse();
            projectile.ApplyOwnerStats(); // the tower may have been upgraded since this one was made
        }

        // If there are none available, create a new instance.
        else
        {
            go = Instantiate(ProjectilePrefab, ProjectileSpawnPoint.position, transform.rotation);
            go.transform.parent = transform;            
            ProjectilePool.Add(go);
            projectile = go.GetComponent<Projectile>();
            projectile.Initialize(this);
        }

        LoadedProjectile = projectile;
    }

    // Coroutine to set cooldown = true until 
    // AttackSpeed seconds have elapsed.
    public IEnumerator WaitForAttackCooldown()
    {
        OnCooldown = true;
        yield return new WaitForSeconds(AttackSpeed);
        OnCooldown = false;
    }
}
