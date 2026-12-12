using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen "Defeat" overlay with a Restart button. Built entirely in code
/// (see Create) so the scene does not need to be edited by hand.
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    public Text Title { get; private set; }
    public Button RestartButton { get; private set; }
    public bool IsShowing { get { return content != null && content.activeSelf; } }

    private GameObject content;
    private GameManager subscribedTo;

    /// <summary>Builds the panel as the top-most child of the given canvas (hidden until defeat).</summary>
    public static GameOverPanel Create(Canvas canvas)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var root = new GameObject("GameOverPanel", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        Stretch(root.GetComponent<RectTransform>());
        var panel = root.AddComponent<GameOverPanel>();

        // Dimmed background that also blocks clicks on the HUD underneath.
        panel.content = new GameObject("Content", typeof(RectTransform), typeof(Image));
        panel.content.transform.SetParent(root.transform, false);
        Stretch(panel.content.GetComponent<RectTransform>());
        panel.content.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        panel.Title = AddText(panel.content.transform, font, "DEFEAT", 96, new Color(0.9f, 0.2f, 0.15f), new Vector2(0, 90));
        AddText(panel.content.transform, font, "The castle has fallen.", 32, Color.white, new Vector2(0, 0));
        panel.RestartButton = AddButton(panel.content.transform, font, "Restart", new Vector2(0, -100));
        panel.RestartButton.onClick.AddListener(() => GameManager.Instance.Restart());

        root.transform.SetAsLastSibling();
        panel.content.SetActive(false);
        return panel;
    }

    void Start()
    {
        subscribedTo = GameManager.Instance;
        subscribedTo.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (subscribedTo != null)
            subscribedTo.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameManager.GameState state)
    {
        content.SetActive(state == GameManager.GameState.Defeat);
        if (IsShowing)
            transform.SetAsLastSibling();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Text AddText(Transform parent, Font font, string value, int size, Color color, Vector2 position)
    {
        var go = new GameObject("Text_" + value.Split(' ')[0], typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(900, size * 1.4f);
        rt.anchoredPosition = position;

        var text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = size >= 64 ? FontStyle.Bold : FontStyle.Normal;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    static Button AddButton(Transform parent, Font font, string label, Vector2 position)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260, 70);
        rt.anchoredPosition = position;
        go.GetComponent<Image>().color = new Color(0.25f, 0.6f, 0.25f);

        var text = AddText(go.transform, font, label, 36, Color.white, Vector2.zero);
        text.rectTransform.sizeDelta = rt.sizeDelta;
        return go.GetComponent<Button>();
    }
}
