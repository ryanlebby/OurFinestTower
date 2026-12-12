using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The title screen: one button per level, locked until the level before it is won,
/// showing the best result so far. Built in code on an empty scene (see SceneBuilder).
/// </summary>
public class MainMenu : MonoBehaviour
{
    static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    static readonly Color ButtonColor = new Color(0.22f, 0.26f, 0.34f, 0.95f);
    static readonly Color LockedColor = new Color(0.16f, 0.16f, 0.18f, 0.9f);

    public LevelCatalog Catalog { get; private set; }

    /// <summary>One button per level, in the catalog's order.</summary>
    public Button[] LevelButtons { get; private set; }

    public Button QuitButton { get; private set; }

    void Start()
    {
        // "OurFinestTower.exe -level Level_02" starts straight on that level, so a built
        // player can be checked without a person clicking through the menu.
        var wanted = LevelFromCommandLine();
        if (!string.IsNullOrEmpty(wanted))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(wanted);
            return;
        }

        Build();
    }

    /// <summary>The scene named after -level on the command line, or null.</summary>
    static string LevelFromCommandLine()
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-level")
                return args[i + 1];

        return null;
    }

    /// <summary>Builds (or rebuilds) the menu. Public so a test can rebuild after changing progress.</summary>
    public void Build()
    {
        Time.timeScale = 1f;
        Catalog = LevelCatalog.Load();

        var canvas = GetComponentInChildren<Canvas>();
        if (canvas == null)
            canvas = BuildCanvas();

        foreach (Transform child in canvas.transform)
            Destroy(child.gameObject);

        UIBuilder.AddText(canvas.transform, "OUR FINEST TOWER", 52, Gold, new Vector2(0, 150), outline: true);
        UIBuilder.AddText(canvas.transform, "Hold the road. Hold the keep.", 18, Color.white, new Vector2(0, 112));

        LevelButtons = new Button[Catalog.Count];
        for (int i = 0; i < Catalog.Count; i++)
        {
            var level = Catalog.levels[i];
            bool unlocked = Progress.IsUnlocked(Catalog, level.id);
            string label = unlocked ? level.title : "Locked";

            var button = UIBuilder.AddButton(canvas.transform, label, new Vector2(300, 46),
                new Vector2(0, 40 - i * 72), unlocked ? ButtonColor : LockedColor);
            button.name = "Btn_Level_" + level.id;
            button.interactable = unlocked;

            var caption = unlocked ? level.blurb : "Win " + PreviousTitle(i) + " to unlock";
            if (unlocked && Progress.HasWon(level.id))
                caption = "Won, best " + Progress.BestHealth(level.id) + " health left. " + level.blurb;

            // Below the button, not across its label.
            var text = UIBuilder.AddText(button.transform, caption, 12, new Color(0.75f, 0.78f, 0.85f), new Vector2(0, -34));
            text.rectTransform.sizeDelta = new Vector2(320, 16);

            string scene = level.scene;
            if (unlocked)
                button.onClick.AddListener(() => SceneManager.LoadScene(scene));

            LevelButtons[i] = button;
        }

        QuitButton = UIBuilder.AddButton(canvas.transform, "Quit", new Vector2(120, 34),
            new Vector2(0, 40 - Catalog.Count * 72 - 16), new Color(0.3f, 0.2f, 0.2f, 0.95f));
        QuitButton.name = "Btn_Quit";
        QuitButton.onClick.AddListener(Quit);
    }

    string PreviousTitle(int index)
    {
        return index > 0 ? Catalog.levels[index - 1].title : "the level before";
    }

    public void Quit()
    {
        Application.Quit();
    }

    Canvas BuildCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600);
        scaler.matchWidthOrHeight = 0f;
        return canvas;
    }
}
