using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The only way towers are managed: click a tower base to open a ring around it.
/// A free base offers the towers you can build; a base with a tower offers Upgrade and Sell.
/// A circle on the ground shows the range in question. Click elsewhere, right click or
/// Escape to close. Built in code (see Create).
/// </summary>
public class RadialMenu : MonoBehaviour
{
    const float Radius = 44f;
    const float OptionSize = 46f;
    const float RayDistance = 250f;

    public TowerBase Target { get; private set; }
    public bool IsOpen { get { return Target != null; } }

    /// <summary>True while the open base has a tower on it (Upgrade and Sell are showing).</summary>
    public bool IsManaging { get { return IsOpen && Target.HasTower; } }

    /// <summary>The build options, one per tower, named Btn_&lt;Tower&gt;.</summary>
    public List<Button> Options { get; private set; }

    public Button UpgradeButton { get; private set; }
    public Button SellButton { get; private set; }

    private Canvas canvas;
    private GameObject buildRing;
    private GameObject manageRing;
    private Text upgradeLabel;
    private Text sellLabel;
    private PlaceTower placer;
    private RangeRing rangeRing;
    private string hovered;

    public static RadialMenu Create(Canvas canvas)
    {
        var root = new GameObject("RadialMenu", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;

        var menu = root.AddComponent<RadialMenu>();
        menu.canvas = canvas;
        menu.buildRing = NewRing(root.transform, "BuildRing");
        menu.manageRing = NewRing(root.transform, "ManageRing");
        menu.Options = new List<Button>();
        return menu;
    }

    static GameObject NewRing(Transform parent, string name)
    {
        var ring = new GameObject(name, typeof(RectTransform));
        ring.transform.SetParent(parent, false);
        ring.SetActive(false);
        return ring;
    }

    void Start()
    {
        placer = FindFirstObjectByType<PlaceTower>();
        rangeRing = RangeRing.Create();
        BuildOptions();
        BuildManageOptions();
    }

    /// <summary>One option per tower prefab the catalog prices, with its icon from Resources/Icons.</summary>
    void BuildOptions()
    {
        var towers = BuildableTowers();

        for (int i = 0; i < towers.Count; i++)
        {
            string tower = towers[i];
            float angle = Mathf.PI - i * 2f * Mathf.PI / towers.Count; // first option on the left
            var position = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius;

            var go = new GameObject("Btn_" + tower, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(buildRing.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(OptionSize, OptionSize);
            rt.anchoredPosition = position;

            var icon = Resources.Load<Sprite>("Icons/Tower_" + tower);
            if (icon == null)
                icon = Resources.Load<Sprite>("Icons/Tower_Unknown");

            var image = go.GetComponent<Image>();
            image.sprite = icon;
            image.color = icon != null ? Color.white : new Color(0.3f, 0.3f, 0.3f);

            string chosen = tower;
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => Choose(chosen));

            go.AddComponent<TowerButtonCost>(); // cost label, and greys out when unaffordable
            var hover = go.AddComponent<RadialOptionHover>();
            hover.Menu = this;
            hover.TowerName = chosen;

            Options.Add(button);
        }
    }

    /// <summary>The towers that exist as prefabs and have a price.</summary>
    public static List<string> BuildableTowers()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Prefabs_Towers == null)
            return new List<string>();

        return gm.Prefabs_Towers
            .Where(p => p != null)
            .Select(p => p.GetComponentInChildren<Tower>())
            .Where(t => t != null)
            .Select(t => t.name)
            .Where(n => gm.Towers == null || gm.Towers.Get(n) != null)
            .Distinct()
            .ToList();
    }

    void BuildManageOptions()
    {
        var size = new Vector2(104f, 30f);
        var grey = new Color(0.16f, 0.16f, 0.2f, 0.92f);

        UpgradeButton = UIBuilder.AddButton(manageRing.transform, "Upgrade", size, new Vector2(0f, 26f), grey);
        UpgradeButton.name = "Btn_Upgrade";
        upgradeLabel = UpgradeButton.GetComponentInChildren<Text>();
        UpgradeButton.onClick.AddListener(Upgrade);

        SellButton = UIBuilder.AddButton(manageRing.transform, "Sell", size, new Vector2(0f, -26f), grey);
        SellButton.name = "Btn_Sell";
        sellLabel = SellButton.GetComponentInChildren<Text>();
        SellButton.onClick.AddListener(Sell);
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
        {
            Close();
            return;
        }

        if (IsOpen)
        {
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
            else
            {
                FollowTarget();
                RefreshManageLabels();
                ShowRange();
            }
        }

        if (Input.GetMouseButtonDown(0) && !PointerOverUI())
        {
            var towerBase = BaseUnderMouse();
            if (towerBase != null)
                OpenFor(towerBase);
            else
                Close();
        }
    }

    /// <summary>Opens the menu on a base: build options when it is free, Upgrade and Sell when it is not.</summary>
    public void OpenFor(TowerBase towerBase)
    {
        Target = towerBase;
        hovered = null;
        bool manage = towerBase.HasTower;
        buildRing.SetActive(!manage);
        manageRing.SetActive(manage);
        transform.SetAsLastSibling();
        FollowTarget();
        RefreshManageLabels();
        ShowRange();
    }

    public void Close()
    {
        Target = null;
        hovered = null;
        if (buildRing != null)
            buildRing.SetActive(false);
        if (manageRing != null)
            manageRing.SetActive(false);
        if (rangeRing != null)
            rangeRing.Hide();
    }

    /// <summary>Builds the chosen tower on the open base (if affordable) and closes the menu.</summary>
    public void Choose(string tower)
    {
        if (Target != null && !Target.HasTower && placer != null && placer.TryPlaceTower(tower, Target))
            Close();
    }

    /// <summary>Buys the next level for the tower on the open base.</summary>
    public void Upgrade()
    {
        if (IsManaging && TowerActions.TryUpgrade(Target.Tower))
        {
            RefreshManageLabels();
            ShowRange();
        }
    }

    /// <summary>Sells the tower on the open base and closes the menu.</summary>
    public void Sell()
    {
        if (IsManaging && TowerActions.Sell(Target))
            Close();
    }

    /// <summary>Called by the build options as the pointer moves over them.</summary>
    public void HoverOption(string tower)
    {
        hovered = tower;
    }

    void RefreshManageLabels()
    {
        if (!IsManaging || upgradeLabel == null)
            return;

        var tower = Target.Tower;
        var gm = GameManager.Instance;

        if (TowerActions.CanUpgrade(tower))
        {
            int cost = TowerActions.UpgradeCost(tower);
            UpgradeButton.gameObject.SetActive(true);
            UpgradeButton.interactable = gm.CanAfford(cost);
            upgradeLabel.text = "Lv " + (tower.Level + 1) + "   " + cost + "g";
            upgradeLabel.color = gm.CanAfford(cost) ? Color.white : new Color(1f, 0.45f, 0.4f);
        }
        else
        {
            UpgradeButton.gameObject.SetActive(false); // nothing left to buy
        }

        sellLabel.text = "Sell  +" + TowerActions.SellValue(tower) + "g";
    }

    /// <summary>Shows the range of the tower on the base, or of the build option under the pointer.</summary>
    void ShowRange()
    {
        if (rangeRing == null || Target == null)
            return;

        if (IsManaging)
        {
            rangeRing.Show(Target.Tower.transform.position, Target.Tower.WorldRange);
            return;
        }

        float range = RangeOf(hovered);
        if (range > 0f)
            rangeRing.Show(Target.Position, range);
        else
            rangeRing.Hide();
    }

    /// <summary>A tower's range at level 1, from the catalog or failing that from its prefab.</summary>
    static float RangeOf(string tower)
    {
        if (string.IsNullOrEmpty(tower) || GameManager.Instance == null)
            return 0f;

        var catalog = GameManager.Instance.Towers;
        var def = catalog == null ? null : catalog.Get(tower);
        if (def != null && def.AtLevel(1) != null)
            return def.AtLevel(1).range;

        var prefab = PlaceTower.TowerPrefab(tower);
        var component = prefab == null ? null : prefab.GetComponentInChildren<Tower>();
        return component == null ? 0f : component.Range;
    }

    void FollowTarget()
    {
        var cam = Camera.main;
        if (cam == null || Target == null)
            return;

        Vector2 local;
        var screen = cam.WorldToScreenPoint(Target.Position);
        var canvasRect = (RectTransform)canvas.transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out local))
            ((RectTransform)transform).anchoredPosition = local;
    }

    static bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    static TowerBase BaseUnderMouse()
    {
        var cam = Camera.main;
        if (cam == null)
            return null;

        RaycastHit hit;
        var ray = cam.ScreenPointToRay(Input.mousePosition);
        LayerMask towerBases = 1 << LayerMask.NameToLayer("TowerBase");
        return Physics.Raycast(ray, out hit, RayDistance, towerBases)
            ? hit.collider.GetComponent<TowerBase>()
            : null;
    }
}
