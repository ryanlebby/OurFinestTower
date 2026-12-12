using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-right button that runs the game at normal or double speed. Pausing and the end of
/// the game override it; it comes back at the chosen speed when play resumes.
/// </summary>
public class SpeedButton : MonoBehaviour
{
    public float Multiplier { get; private set; }
    public Button Button { get; private set; }
    public Text Label { get; private set; }

    public static SpeedButton Create(Canvas canvas)
    {
        var root = new GameObject("SpeedButton", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        UIBuilder.Anchor(root.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(70, 28), new Vector2(-12, -62));

        var speed = root.AddComponent<SpeedButton>();
        speed.Multiplier = 1f;
        speed.Button = UIBuilder.AddButton(root.transform, "x1", new Vector2(70, 28), Vector2.zero, new Color(0.22f, 0.26f, 0.34f, 0.9f));
        speed.Button.name = "Btn_Speed";
        speed.Label = speed.Button.GetComponentInChildren<Text>();
        speed.Button.onClick.AddListener(speed.Toggle);
        return speed;
    }

    public void Toggle()
    {
        SetSpeed(Multiplier >= 2f ? 1f : 2f);
    }

    public void SetSpeed(float multiplier)
    {
        Multiplier = multiplier;
        Label.text = "x" + (multiplier >= 2f ? "2" : "1");

        // Don't start the clock again if the game is paused or over.
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying && Time.timeScale > 0f)
            Time.timeScale = multiplier;
    }
}
