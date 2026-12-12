using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBase : MonoBehaviour {

    public int maxHealth = 10;

    private int currentHealth;

    public int CurrentHealth { get { return currentHealth; } }

	void Start () {
        currentHealth = maxHealth;
        MainPanel.Instance.SetBaseHPDisplay(currentHealth, maxHealth);
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0)
            return; // already destroyed

        currentHealth = Mathf.Max(0, currentHealth - damage);
        Debug.Log(string.Format("Castle takes {0} damage. {1} / {2}", damage, currentHealth, maxHealth));
        MainPanel.Instance.SetBaseHPDisplay(currentHealth, maxHealth);

        if (currentHealth == 0)
            KillBase();
    }

    public void KillBase()
    {
        Debug.Log("Castle destroyed");
        GameManager.Instance.TriggerDefeat();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag == "Unit")
        {
            TakeDamage(1);
            other.GetComponent<Unit>().Deactivate();
        }
    }
}
