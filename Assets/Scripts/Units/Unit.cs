using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Unit : MonoBehaviour {

    public string Name;
    public float MoveSpeed = 6f;
    public float BaseAnimatorSpeed = 4.5f;
    public float MaxHealth = 20f;    
    public float YOffset = 0;
    public int Rarity = 100;
    public Transform ProjectileContactPoint;
    public Image HealthBar;

    public float Health { get; set; }

    // The prefab's own MaxHealth, before any level scaling; -1 until it is first needed.
    private float prefabHealth = -1f;
    public bool IsAlive { get { return Health > 0 && gameObject.activeSelf; } }

    // Health is set in Awake too, so a unit can be damaged in the frame it spawns.
    void Awake () {
        Health = MaxHealth;
    }

    void Start () {
        Health = MaxHealth;
        // Not every unit is animated: the geometric ones (Sphere, Cube, Cylinder) have no Animator.
        var animator = GetComponent<Animator>();
        if (animator != null)
            animator.speed = MoveSpeed / BaseAnimatorSpeed;
        transform.position += new Vector3(0, 1, 0) * YOffset;
    }

    /// <summary>
    /// Scales this unit's health for the level it is fighting in. Safe to call again on a pooled
    /// unit: the prefab's own figure is kept, so the scale never compounds.
    /// </summary>
    public void ApplyHealthScale(float scale)
    {
        if (prefabHealth < 0f)
            prefabHealth = MaxHealth;

        MaxHealth = prefabHealth * (scale > 0f ? scale : 1f);
        Health = MaxHealth;

        if (HealthBar != null)
            HealthBar.fillAmount = 1f;
    }

    // Not "Reset": Unity calls a method with that name when the component is added in the editor.
    public void ResetForReuse()
    {
        var buffs = GetComponent<TRAIT_Buffable>();
        if (buffs != null)
            buffs.ClearAll(); // a reused unit must not keep buffs from its last life

        Health = MaxHealth;
        HealthBar.fillAmount = 1;
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive)
            return; // already killed (for example by an earlier splash hit)

        Health -= damage;

        HealthBar.fillAmount = Health / MaxHealth;

        if (Health <= 0)
        {
            GameManager.Instance.AddGold(GameManager.Instance.Economy.KillReward(Name));
            Deactivate();
        }
    }

    /// <summary>The unit got to the end of its path: it hits the castle and leaves the field.</summary>
    public void ReachedEnd()
    {
        if (!gameObject.activeSelf)
            return;

        var castle = FindFirstObjectByType<PlayerBase>();
        if (castle != null)
            castle.TakeDamage(1);
        Deactivate();
    }

    public void Deactivate()
    {
        GameManager.Instance.ActiveUnits.Remove(this);
        this.gameObject.SetActive(false);
    }

    public void SetActive(bool active)
    {
        this.gameObject.SetActive(active);

        if (active)
        {
            ResetForReuse();
            this.GetComponentInParent<Pathing>().ResetForReuse();
        }
    }
}
