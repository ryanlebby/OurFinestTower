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

    /// <summary>Only shown after a win, and only when there is a level after this one.</summary>
    public Button NextLevelButton { get; private set; }
    public Button MenuButton { get; private set; }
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

        panel.NextLevelButton = UIBuilder.AddButton(parent, "Next level", new Vector2(170, 46), new Vector2(0, -114), new Color(0.25f, 0.5f, 0.7f));
        panel.NextLevelButton.name = "Btn_NextLevel";
        panel.NextLevelButton.onClick.AddListener(panel.LoadNextLevel);
        panel.NextLevelButton.gameObject.SetActive(false);

        panel.MenuButton = UIBuilder.AddButton(parent, "Main menu", new Vector2(170, 38), new Vector2(0, -168), new Color(0.3f, 0.32f, 0.38f));
        panel.MenuButton.name = "Btn_MainMenu";
        panel.MenuButton.onClick.AddListener(GameManager.LoadMainMenu);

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

    /// <summary>The level after this one, or null (the last level, or a scene with no entry).</summary>
    public LevelDef NextLevel()
    {
        var gm = GameManager.Instance;
        return gm == null || gm.Levels == null || gm.Level == null ? null : gm.Levels.Next(gm.Level.id);
    }

    public void LoadNextLevel()
    {
        var next = NextLevel();
        if (next != null)
            GameManager.LoadLevel(next.scene);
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

        bool showNext = state == GameManager.GameState.Victory && NextLevel() != null;
        NextLevelButton.gameObject.SetActive(showNext);

        // Close the gap when there is no next level to offer.
        ((RectTransform)MenuButton.transform).anchoredPosition = new Vector2(0, showNext ? -168 : -114);

        content.SetActive(state != GameManager.GameState.Playing);
        if (IsShowing)
            transform.SetAsLastSibling();
    }
}
