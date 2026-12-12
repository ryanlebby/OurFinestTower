using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Added at runtime to each radial-menu tower option (named "Btn_&lt;Tower&gt;"): shows the
/// tower's cost and disables the option while the player can't afford it.
/// </summary>
[RequireComponent(typeof(Button))]
public class TowerButtonCost : MonoBehaviour
{
    public string TowerName { get; private set; }
    public int Cost { get; private set; }
    public Text CostLabel { get; private set; }

    private Button button;

    void Start()
    {
        button = GetComponent<Button>();
        TowerName = name.Substring("Btn_".Length);

        if (PlaceTower.TowerPrefab(TowerName) == null)
        {
            Destroy(this); // not a tower button
            return;
        }

        Cost = PlaceTower.TowerCost(TowerName);
        CostLabel = UIBuilder.AddText(transform, Cost + "g", 14, Color.white, Vector2.zero, outline: true);
        var rt = CostLabel.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 18f);
        rt.anchoredPosition = new Vector2(0f, 2f);
    }

    void Update()
    {
        if (CostLabel == null)
            return;

        bool affordable = GameManager.Instance.IsPlaying && GameManager.Instance.CanAfford(Cost);
        button.interactable = affordable;
        CostLabel.color = affordable ? Color.white : new Color(1f, 0.45f, 0.4f);
    }
}
