using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {

    public enum GameState { Playing, Defeat }

    public List<Unit> ActiveUnits = new List<Unit>();
    public List<UnitPath> Paths;
    public List<GameObject> Prefabs_Towers;

    public static GameManager Instance;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying { get { return State == GameState.Playing; } }

    /// <summary>Raised whenever State changes (for example to Defeat).</summary>
    public event Action<GameState> StateChanged;

    // Awake, not Start: other scripts may use Instance in their Start.
    void Awake () {
        Instance = this;
        Time.timeScale = 1f;
    }

    /// <summary>Ends the game as a loss: freezes time and notifies listeners (the game-over panel).</summary>
    public void TriggerDefeat()
    {
        if (State != GameState.Playing)
            return;

        State = GameState.Defeat;
        Time.timeScale = 0f;
        Debug.Log("Game over: defeat");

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
