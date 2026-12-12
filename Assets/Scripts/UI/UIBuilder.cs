using UnityEngine;
using UnityEngine.UI;

/// <summary>Helpers for building uGUI elements in code, so UI can be added without editing scenes.</summary>
public static class UIBuilder
{
    private static Font font;

    public static Font DefaultFont
    {
        get
        {
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    /// <summary>Makes the rect fill its parent.</summary>
    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>Anchors the rect to a point of its parent (for example (0.5, 1) = top centre).</summary>
    public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
    }

    public static GameObject AddPanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    /// <summary>Adds a centred text element. Position is relative to the parent's centre.</summary>
    public static Text AddText(Transform parent, string value, int size, Color color, Vector2 position, bool outline = false)
    {
        var go = new GameObject("Text_" + value.Split(' ')[0], typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(900, size * 1.4f);
        rt.anchoredPosition = position;

        var text = go.GetComponent<Text>();
        text.font = DefaultFont;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = size >= 64 ? FontStyle.Bold : FontStyle.Normal;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        if (outline)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(2f, -2f);
        }
        return text;
    }

    public static Button AddButton(Transform parent, string label, Vector2 size, Vector2 position, Color color)
    {
        var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        go.GetComponent<Image>().color = color;

        var text = AddText(go.transform, label, Mathf.RoundToInt(size.y * 0.5f), Color.white, Vector2.zero);
        text.rectTransform.sizeDelta = size;
        return go.GetComponent<Button>();
    }
}
