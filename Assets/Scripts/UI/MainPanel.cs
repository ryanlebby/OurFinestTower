using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MainPanel : MonoBehaviour {

    public Text baseHPDisplay;
    public Slider baseHPSlider;
    public static MainPanel Instance;

	// Awake, not Start: other scripts (PlayerBase) use Instance in their Start.
	void Awake () {
        Instance = this;

        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            WaveDisplay.Create(canvas.rootCanvas);
            GoldDisplay.Create(canvas.rootCanvas);
            SpeedButton.Create(canvas.rootCanvas);
            RadialMenu.Create(canvas.rootCanvas);
            PauseMenu.Create(canvas.rootCanvas);
            GameOverPanel.Create(canvas.rootCanvas); // last, so it draws on top
            StripSidePanel();
        }
	}

    /// <summary>
    /// Clears away the 2018 side panel: the radial menu builds towers now, and the panel covered
    /// about a third of the map. Its tower buttons and background go; the castle health display
    /// moves to the top left corner. Done in code so the scene file stays as it is.
    /// </summary>
    private void StripSidePanel()
    {
        foreach (var button in GetComponentsInChildren<Button>(true))
            if (button.name.StartsWith("Btn_"))
                Destroy(button.gameObject);

        var background = GetComponent<Image>();
        if (background != null)
            Destroy(background);

        // What is left of the panel becomes a small box in the top left corner, holding the
        // castle's health label and bar side by side.
        var panel = transform as RectTransform;
        if (panel != null)
            UIBuilder.Anchor(panel, new Vector2(0f, 1f), new Vector2(170f, 48f), new Vector2(14f, -12f));

        var label = transform.Find("Label_BaseHP") as RectTransform;
        if (label != null)
            label.anchoredPosition = new Vector2(-48f, 0f);

        if (baseHPSlider != null)
            ((RectTransform)baseHPSlider.transform).anchoredPosition = new Vector2(42f, 0f);

        // Against the map the old panel colours are hard to read, and "10 / 10" was clipped
        // by the narrow bar it sits on.
        if (label != null)
        {
            var labelText = label.GetComponent<Text>();
            if (labelText != null)
            {
                labelText.color = Color.white;
                labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (labelText.GetComponent<Outline>() == null)
                {
                    var outline = labelText.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                    outline.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }
        }

        if (baseHPDisplay != null)
        {
            baseHPDisplay.horizontalOverflow = HorizontalWrapMode.Overflow;
            baseHPDisplay.alignment = TextAnchor.MiddleCenter;
            baseHPDisplay.color = Color.white;
        }
    }

    public void SetBaseHPDisplay(int current, int max)
    {
        baseHPDisplay.text = current.ToString() + " / " + max.ToString();
        baseHPSlider.value = ((float)current / (float)max); 
    }
}
