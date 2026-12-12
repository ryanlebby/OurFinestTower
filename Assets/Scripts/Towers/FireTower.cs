using System.Linq;
using UnityEngine;

/// <summary>
/// A short-range tower with no projectile: every AttackSpeed seconds it burns every unit
/// within Range at once, which makes it the answer to a tight crowd. Its flames only
/// play while something is in reach. Stats come from Resources/Balance/towers.json.
/// </summary>
public class FireTower : Tower
{
    private ParticleSystem[] flames;
    private bool burning = true;

    new void Start()
    {
        base.Start();
        flames = GetComponentsInChildren<ParticleSystem>();
        SetBurning(false);
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            SetBurning(false);
            return;
        }

        RefreshUnitsInRange();
        bool anythingInRange = UnitsInRange.Count > 0;

        if (anythingInRange && !OnCooldown)
        {
            Burn();
            StartCoroutine("WaitForAttackCooldown");
        }

        SetBurning(anythingInRange);
    }

    /// <summary>Damages everything in range. Takes a copy first: a kill changes the list.</summary>
    public void Burn()
    {
        foreach (var unit in UnitsInRange.ToArray())
            if (unit != null && unit.IsAlive)
                unit.TakeDamage(AttackPower);
    }

    void SetBurning(bool on)
    {
        if (flames == null || burning == on)
            return;

        burning = on;
        foreach (var flame in flames)
        {
            if (flame == null)
                continue;
            var emission = flame.emission;
            emission.enabled = on;
        }
    }

    /// <summary>True while the flames are lit (something is in range).</summary>
    public bool IsBurning { get { return burning; } }
}
