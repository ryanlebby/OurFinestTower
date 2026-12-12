using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen end-of-game overlay (Defeat or Victory) with a restart button.
/// Built entirely in code (see Create) so the scene does not need to be edited by hand.
/// </summary>
public class GameOverPanel : MonoBehaviour
{
    static readonly Color DefeatColor = new Color(0.9f, 0.2f, 0.15f);
    static readonly Color VictoryColor = new Color(1f, 0.8f, 0.2f);

    public Text Title { get; private set; }
    public Text Subtitle { get; private set; }
    public Text ButtonLabel { get; private set; }
    public Button RestartButton { get; private set; }
    public bool IsShowing { get { return content != null && content.activeSelf; } }

    private GameObject content;
    private GameManager subscribedTo;

    /// <summary>Builds the panel as the top-most child of the given canvas (hidden until the game ends).</summary>
    public static GameOverPanel Create(Canvas canvas)
    {
        var root = new GameObject("GameOverPanel", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        UIBuilder.Stretch(root.GetComponent<RectTransform>());
        var panel = root.AddComponent<GameOverPanel>();

        // Dimmed background that also blocks clicks on the HUD underneath.
        panel.content = UIBuilder.AddPanel(root.transform, "Content", new Color(0f, 0f, 0f, 0.75f));
        UIBuilder.Stretch(panel.content.GetComponent<RectTransform>());

        var parent = panel.content.transform;
        panel.Title = UIBuilder.AddText(parent, "DEFEAT", 60, DefeatColor, new Vector2(0, 60), outline: true);
        panel.Subtitle = UIBuilder.AddText(parent, "The castle has fallen.", 22, Color.white, new Vector2(0, 5));
        panel.RestartButton = UIBuilder.AddButton(parent, "Restart", new Vector2(170, 46), new Vector2(0, -60), new Color(0.25f, 0.6f, 0.25f));
        panel.ButtonLabel = panel.RestartButton.GetComponentInChildren<Text>();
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
        if (state == GameManager.GameState.Defeat)
        {
            Title.text = "DEFEAT";
            Title.color = DefeatColor;
            Subtitle.text = "The castle has fallen.";
            ButtonLabel.text = "Restart";
        }
        else if (state == GameManager.GameState.Victory)
        {
            var spawner = FindFirstObjectByType<UnitSpawner>();
            Title.text = "VICTORY";
            Title.color = VictoryColor;
            Subtitle.text = spawner != null && spawner.TotalWaves > 0
                ? string.Format("The castle stands! All {0} waves defeated.", spawner.TotalWaves)
                : "The castle stands!";
            ButtonLabel.text = "Play Again";
        }

        content.SetActive(state != GameManager.GameState.Playing);
        if (IsShowing)
            transform.SetAsLastSibling();
    }
}
