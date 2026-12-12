using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Escape pauses the game and offers Resume, Restart and Main menu. Built in code.
/// Escape also closes the radial menu, so the menu only opens when nothing else uses it.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    public bool IsShowing { get { return content != null && content.activeSelf; } }
    public Button ResumeButton { get; private set; }
    public Button RestartButton { get; private set; }
    public Button MenuButton { get; private set; }

    private GameObject content;
    private RadialMenu radial;
    private SpeedButton speed;

    public static PauseMenu Create(Canvas canvas)
    {
        var root = new GameObject("PauseMenu", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        UIBuilder.Stretch(root.GetComponent<RectTransform>());
        var menu = root.AddComponent<PauseMenu>();

        menu.content = UIBuilder.AddPanel(root.transform, "Content", new Color(0f, 0f, 0f, 0.7f));
        UIBuilder.Stretch(menu.content.GetComponent<RectTransform>());

        var parent = menu.content.transform;
        UIBuilder.AddText(parent, "PAUSED", 48, Color.white, new Vector2(0, 90), outline: true);
        menu.ResumeButton = UIBuilder.AddButton(parent, "Resume", new Vector2(170, 42), new Vector2(0, 20), new Color(0.25f, 0.6f, 0.25f));
        menu.RestartButton = UIBuilder.AddButton(parent, "Restart", new Vector2(170, 42), new Vector2(0, -32), new Color(0.3f, 0.35f, 0.45f));
        menu.MenuButton = UIBuilder.AddButton(parent, "Main menu", new Vector2(170, 42), new Vector2(0, -84), new Color(0.3f, 0.35f, 0.45f));

        menu.ResumeButton.onClick.AddListener(menu.Resume);
        menu.RestartButton.onClick.AddListener(() => GameManager.Instance.Restart());
        menu.MenuButton.onClick.AddListener(GameManager.LoadMainMenu);

        menu.content.SetActive(false);
        return menu;
    }

    void Start()
    {
        radial = FindFirstObjectByType<RadialMenu>();
        speed = FindFirstObjectByType<SpeedButton>();
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (IsShowing)
        {
            Resume();
            return;
        }

        // Escape closes the radial menu first; it takes a second press to pause.
        bool radialWasOpen = radial != null && radial.IsOpen;
        if (!radialWasOpen && GameManager.Instance != null && GameManager.Instance.IsPlaying)
            Pause();
    }

    public void Pause()
    {
        content.SetActive(true);
        transform.SetAsLastSibling();
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        content.SetActive(false);
        Time.timeScale = speed != null ? speed.Multiplier : 1f;
    }
}
