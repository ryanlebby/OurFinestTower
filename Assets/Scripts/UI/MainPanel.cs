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
            TowerButtonCost.AttachAll(canvas.rootCanvas.transform);
            WaveDisplay.Create(canvas.rootCanvas);
            GoldDisplay.Create(canvas.rootCanvas);
            RadialMenu.Create(canvas.rootCanvas);
            GameOverPanel.Create(canvas.rootCanvas); // last, so it draws on top
        }
	}

    public void SetBaseHPDisplay(int current, int max)
    {
        baseHPDisplay.text = current.ToString() + " / " + max.ToString();
        baseHPSlider.value = ((float)current / (float)max); 
    }
}
