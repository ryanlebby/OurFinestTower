using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-right HUD: current gold, plus short notices such as "Not enough gold".
/// Built in code (see Create).
/// </summary>
public class GoldDisplay : MonoBehaviour
{
    static readonly Color GoldColor = new Color(1f, 0.82f, 0.25f);
    const float NoticeSeconds = 1.5f;

    public Text GoldLabel { get; private set; }
    public Text NoticeLabel { get; private set; }

    private float noticeUntil;

    public static GoldDisplay Create(Canvas canvas)
    {
        var root = new GameObject("GoldDisplay", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        UIBuilder.Anchor(root.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(220, 60), new Vector2(-10, -6));
        var display = root.AddComponent<GoldDisplay>();

        display.GoldLabel = UIBuilder.AddText(root.transform, "", 24, GoldColor, new Vector2(0, 14), outline: true);
        display.GoldLabel.alignment = TextAnchor.MiddleRight;
        display.GoldLabel.rectTransform.sizeDelta = new Vector2(220, 32);

        display.NoticeLabel = UIBuilder.AddText(root.transform, "", 16, new Color(1f, 0.45f, 0.4f), new Vector2(0, -12), outline: true);
        display.NoticeLabel.alignment = TextAnchor.MiddleRight;
        display.NoticeLabel.rectTransform.sizeDelta = new Vector2(220, 24);
        return display;
    }

    /// <summary>Shows a short message under the gold counter (if the HUD exists).</summary>
    public static void ShowNotice(string message)
    {
        var display = FindFirstObjectByType<GoldDisplay>();
        if (display == null)
            return;
        display.NoticeLabel.text = message;
        display.noticeUntil = Time.unscaledTime + NoticeSeconds;
    }

    void Update()
    {
        if (GameManager.Instance == null)
            return;

        GoldLabel.text = "Gold: " + GameManager.Instance.Gold;
        if (NoticeLabel.text.Length > 0 && Time.unscaledTime > noticeUntil)
            NoticeLabel.text = "";
    }
}
