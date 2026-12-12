using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-centre HUD: "Wave 2 / 5" and "Next wave in 6". Built in code (see Create);
/// hidden when the level has no waves.
/// </summary>
public class WaveDisplay : MonoBehaviour
{
    public Text WaveLabel { get; private set; }
    public Text CountdownLabel { get; private set; }

    private UnitSpawner spawner;

    public static WaveDisplay Create(Canvas canvas)
    {
        var root = new GameObject("WaveDisplay", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        UIBuilder.Anchor(root.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(300, 56), new Vector2(0, -4));
        var display = root.AddComponent<WaveDisplay>();

        display.WaveLabel = UIBuilder.AddText(root.transform, "", 24, Color.white, new Vector2(0, 12), outline: true);
        display.CountdownLabel = UIBuilder.AddText(root.transform, "", 16, new Color(1f, 0.85f, 0.4f), new Vector2(0, -12), outline: true);
        return display;
    }

    void Start()
    {
        spawner = FindFirstObjectByType<UnitSpawner>();
        if (spawner == null || !spawner.WaveMode)
            gameObject.SetActive(false);
    }

    void Update()
    {
        if (spawner == null || !spawner.WaveMode)
            return;

        WaveLabel.text = spawner.CurrentWave == 0
            ? "Get ready!"
            : string.Format("Wave {0} / {1}", spawner.CurrentWave, spawner.TotalWaves);

        CountdownLabel.text = spawner.NextWaveIn > 0
            ? string.Format("{0} in {1}", spawner.CurrentWave == 0 ? "First wave" : "Next wave", Mathf.CeilToInt(spawner.NextWaveIn))
            : "";
    }
}
