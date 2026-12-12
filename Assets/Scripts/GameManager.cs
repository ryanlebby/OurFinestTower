using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {

    public enum GameState { Playing, Defeat, Victory }

    public List<Unit> ActiveUnits = new List<Unit>();
    public List<UnitPath> Paths;
    public List<GameObject> Prefabs_Towers;

    public static GameManager Instance;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying { get { return State == GameState.Playing; } }

    /// <summary>Raised whenever State changes (for example to Defeat).</summary>
    public event Action<GameState> StateChanged;

    public EconomySettings Economy { get; private set; }

    /// <summary>What towers cost and what they do (Resources/Balance/towers.json).</summary>
    public TowerCatalog Towers { get; private set; }

    /// <summary>The levels and their order (Resources/Levels/levels.json).</summary>
    public LevelCatalog Levels { get; private set; }

    /// <summary>This scene's entry in the level catalog, or null if it has none.</summary>
    public LevelDef Level { get; private set; }

    public const string MainMenuScene = "MainMenu";

    public int Gold { get; private set; }

    // Awake, not Start: other scripts may use Instance in their Start.
    void Awake () {
        Instance = this;
        Time.timeScale = 1f;
        Economy = EconomySettings.Load();
        Towers = TowerCatalog.Load();
        Levels = LevelCatalog.Load();
        Level = Levels.ForScene(SceneManager.GetActiveScene().name);

        // A level may carry its own purse; 0 means "use the figure in economy.json".
        Gold = Level != null && Level.startingGold > 0 ? Level.startingGold : Economy.startingGold;
    }

    public bool CanAfford(int cost)
    {
        return Gold >= cost;
    }

    /// <summary>Spends gold if there is enough; returns false (and spends nothing) otherwise.</summary>
    public bool TrySpend(int cost)
    {
        if (cost > Gold)
            return false;
        Gold -= cost;
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount > 0 && IsPlaying)
            Gold += amount;
    }

    /// <summary>Ends the game as a loss: freezes time and notifies listeners (the game-over panel).</summary>
    public void TriggerDefeat()
    {
        EndGame(GameState.Defeat);
    }

    /// <summary>Ends the game as a win (all waves cleared).</summary>
    public void TriggerVictory()
    {
        EndGame(GameState.Victory);
    }

    private void EndGame(GameState result)
    {
        if (State != GameState.Playing)
            return;

        State = result;
        Time.timeScale = 0f;

        if (result == GameState.Victory && Level != null)
        {
            var castle = FindFirstObjectByType<PlayerBase>();
            Progress.MarkWon(Level.id, castle != null ? castle.CurrentHealth : 0);
        }
        Debug.Log("Game over: " + result);

        if (StateChanged != null)
            StateChanged(State);
    }

    /// <summary>Reloads the current scene from scratch.</summary>
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Loads another level by scene name.</summary>
    public static void LoadLevel(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>Back to the title screen.</summary>
    public static void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    public UnitPath GetUnitPath()
    {
        if (Paths.Count == 0)
            return null;

        return Paths[UnityEngine.Random.Range(0, Paths.Count)];
    }
}
