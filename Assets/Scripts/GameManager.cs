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

    public int Gold { get; private set; }

    // Awake, not Start: other scripts may use Instance in their Start.
    void Awake () {
        Instance = this;
        Time.timeScale = 1f;
        Economy = EconomySettings.Load();
        Towers = TowerCatalog.Load();
        Gold = Economy.startingGold;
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

    public UnitPath GetUnitPath()
    {
        if (Paths.Count == 0)
            return null;

        return Paths[UnityEngine.Random.Range(0, Paths.Count)];
    }
}
