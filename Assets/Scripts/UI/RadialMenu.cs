using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Click a free tower base to open a ring of tower choices around it; click one to
/// build it there (it costs gold like the side-panel buttons). Click elsewhere,
/// right click or Escape to close. Built in code (see Create).
/// </summary>
public class RadialMenu : MonoBehaviour
{
    const float Radius = 44f;
    const float OptionSize = 46f;
    const float RayDistance = 250f;

    public TowerBase Target { get; private set; }
    public bool IsOpen { get { return Target != null; } }
    public List<Button> Options { get; private set; }

    private Canvas canvas;
    private GameObject ring;
    private PlaceTower placer;

    public static RadialMenu Create(Canvas canvas)
    {
        var root = new GameObject("RadialMenu", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;

        var menu = root.AddComponent<RadialMenu>();
        menu.canvas = canvas;
        menu.ring = new GameObject("Ring", typeof(RectTransform));
        menu.ring.transform.SetParent(root.transform, false);
        menu.ring.SetActive(false);
        menu.Options = new List<Button>();
        return menu;
    }

    void Start()
    {
        placer = FindFirstObjectByType<PlaceTower>();

        // One option per tower button in the HUD (Btn_<Tower>), reusing its icon.
        var towerButtons = canvas.GetComponentsInChildren<Button>(true)
            .Where(b => b.name.StartsWith("Btn_") && !b.transform.IsChildOf(transform))
            .Where(b => PlaceTower.TowerPrefab(b.name.Substring(4)) != null)
            .ToList();

        for (int i = 0; i < towerButtons.Count; i++)
        {
            string tower = towerButtons[i].name.Substring(4);
            float angle = Mathf.PI - i * 2f * Mathf.PI / towerButtons.Count; // first option on the left; two options sit left and right
            var pos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius;

            var go = new GameObject("Btn_" + tower, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(ring.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(OptionSize, OptionSize);
            rt.anchoredPosition = pos;

            var image = go.GetComponent<Image>();
            var source = towerButtons[i].GetComponent<Image>();
            image.sprite = source != null ? source.sprite : null;
            image.color = source != null && source.sprite != null ? Color.white : new Color(0.3f, 0.3f, 0.3f);

            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => Choose(tower));
            go.AddComponent<TowerButtonCost>(); // cost label + disabled when unaffordable
            Options.Add(button);
        }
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
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape) || Target.HasTower)
                Close();
            else
                FollowTarget();
        }

        if (Input.GetMouseButtonDown(0) && !PointerOverUI() && (placer == null || !placer.IsPlacing))
        {
            var towerBase = BaseUnderMouse();
            if (towerBase != null && !towerBase.HasTower)
                OpenFor(towerBase);
            else
                Close();
        }
    }

    public void OpenFor(TowerBase towerBase)
    {
        Target = towerBase;
        ring.SetActive(true);
        transform.SetAsLastSibling();
        FollowTarget();
    }

    public void Close()
    {
        Target = null;
        if (ring != null)
            ring.SetActive(false);
    }

    /// <summary>Builds the chosen tower on the open base (if affordable) and closes the menu.</summary>
    public void Choose(string tower)
    {
        if (Target != null && placer != null && placer.TryPlaceTower(tower, Target))
            Close();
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
