using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Spawns units along Path. If Resources/Waves/&lt;scene name&gt;.json exists the
/// level runs in wave mode (see WaveSet) and clearing the last wave wins;
/// otherwise units spawn at random forever (the original prototype behaviour).
/// </summary>
public class UnitSpawner : MonoBehaviour {

    public float MinSpawnTimer = 0.5f;
    public float MaxSpawnTimer = 2.5f;
    public List<GameObject> UnitPrefabs = new List<GameObject>();
    public UnitPath Path;

    private UnitPool UnitPool = new UnitPool();
    private float SpawnTimer;
    private Coroutine waveRoutine;

    public WaveSet Waves { get; private set; }
    public bool WaveMode { get { return Waves != null; } }
    /// <summary>1-based number of the current wave; 0 before the first wave.</summary>
    public int CurrentWave { get; private set; }
    public int TotalWaves { get { return WaveMode ? Waves.waves.Count : 0; } }
    /// <summary>Seconds until the next wave starts, or 0 while a wave is running.</summary>
    public float NextWaveIn { get; private set; }
    public bool AllWavesSpawned { get; private set; }

    /// <summary>Raised when a wave starts (argument: 1-based wave number).</summary>
    public event Action<int> WaveStarted;
    /// <summary>Raised when the field is clear after a wave (argument: 1-based wave number).</summary>
    public event Action<int> WaveCleared;

    public IEnumerable<string> UnitNames
    {
        get { return UnitPrefabs.Where(p => p != null).Select(p => p.GetComponent<Unit>().Name); }
    }

    // Awake, not Start: the HUD checks WaveMode in its Start.
    void Awake()
    {
        var waves = WaveSet.LoadForLevel(SceneManager.GetActiveScene().name);
        if (waves != null)
            StartWaves(waves);
    }

    private void Update()
    {
        if (WaveMode)
            return;

        SpawnTimer -= Time.deltaTime;

        if (SpawnTimer < 0)
        {
            SpawnUnit();
            ResetTimer();
        }
    }

    /// <summary>Starts (or restarts) wave mode with the given waves.</summary>
    public void StartWaves(WaveSet waves)
    {
        var problems = waves.Validate(UnitNames.ToList());
        if (problems.Count > 0)
        {
            Debug.LogError("Invalid waves: " + string.Join("; ", problems.ToArray()));
            return;
        }

        if (waveRoutine != null)
            StopCoroutine(waveRoutine);

        Waves = waves;
        CurrentWave = 0;
        AllWavesSpawned = false;
        waveRoutine = StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        yield return Countdown(Waves.firstWaveDelay);

        for (int i = 0; i < Waves.waves.Count; i++)
        {
            CurrentWave = i + 1;
            if (WaveStarted != null)
                WaveStarted(CurrentWave);

            foreach (var group in Waves.waves[i].groups)
            {
                if (group.delay > 0)
                    yield return new WaitForSeconds(group.delay);

                for (int n = 0; n < group.count; n++)
                {
                    SpawnUnit(group.unit);
                    if (n < group.count - 1 && group.interval > 0)
                        yield return new WaitForSeconds(group.interval);
                }
            }

            bool lastWave = i == Waves.waves.Count - 1;
            if (lastWave)
                AllWavesSpawned = true;

            // Wait for the field to clear before the next countdown (or victory).
            while (GameManager.Instance.ActiveUnits.Count > 0)
                yield return null;

            if (WaveCleared != null)
                WaveCleared(CurrentWave);

            if (!lastWave)
            {
                GameManager.Instance.AddGold(GameManager.Instance.Economy.waveClearBonus);
                yield return Countdown(Waves.timeBetweenWaves);
            }
        }

        GameManager.Instance.TriggerVictory();
    }

    private IEnumerator Countdown(float seconds)
    {
        NextWaveIn = seconds;
        while (NextWaveIn > 0)
        {
            yield return null;
            NextWaveIn -= Time.deltaTime;
        }
        NextWaveIn = 0;
    }

    public void ResetTimer()
    {
        SpawnTimer = UnityEngine.Random.Range(MinSpawnTimer, MaxSpawnTimer);
    }

    // True = store units in UnitPool for re-use
    // False = always create a new instance. Use ONLY IN TESTING!
    public void SpawnUnit(bool enableUnitPooling = true)
    {
        SpawnUnit(RandomUnitName(), enableUnitPooling);
    }

    public void SpawnUnit(string unitName, bool enableUnitPooling = true)
    {
        GameObject unitGO = enableUnitPooling ? UnitPool.GetByName(unitName) : null;

        if (unitGO != null)
        {
            unitGO.GetComponent<Unit>().ResetForReuse();
            unitGO.GetComponent<Pathing>().ResetForReuse();
            unitGO.transform.LookAt(Path.At(0));
            unitGO.SetActive(true);
        }
        else
        {
            var prefab = UnitPrefabs.SingleOrDefault(u => u.GetComponent<Unit>().Name == unitName);
            if (prefab == null)
            {
                Debug.LogError("UnitSpawner: no unit prefab named " + unitName);
                return;
            }

            unitGO = Instantiate(prefab, transform.position, Quaternion.identity);
            unitGO.GetComponent<Pathing>().Path = Path;
            unitGO.transform.LookAt(Path.At(0));
            unitGO.transform.parent = this.transform;

            if (enableUnitPooling)
                UnitPool.Add(unitGO);
        }

        var unit = unitGO.GetComponent<Unit>();
        unit.ApplyHealthScale(CurrentHealthScale());
        GameManager.Instance.ActiveUnits.Add(unit);
    }

    /// <summary>
    /// How tough the enemies arriving now are, as a multiple of their prefab health.
    /// The level's figure in levels.json is what the last wave reaches. The first half of the
    /// level is left alone - a few level 1 towers cannot fight reinforced units and the run is
    /// over before it starts - and the scale ramps evenly over the second half. Without it a
    /// full board of maxed towers makes the late waves a formality, however many units they hold.
    /// </summary>
    public float CurrentHealthScale()
    {
        if (GameManager.Instance == null || GameManager.Instance.Level == null)
            return 1f;

        if (!WaveMode)
            return 1f;

        return HealthScaleFor(CurrentWave, TotalWaves, GameManager.Instance.Level.HealthScale);
    }

    /// <summary>The ramp itself, so it can be checked without playing a level.</summary>
    public static float HealthScaleFor(int wave, int totalWaves, float full)
    {
        if (full <= 1f || totalWaves < 2 || wave < 1)
            return 1f;

        int plain = totalWaves / 2;              // waves up to here are as the prefabs made them
        if (wave <= plain)
            return 1f;

        float through = (wave - plain) / (float)(totalWaves - plain);
        return Mathf.Lerp(1f, full, through);
    }

    private string RandomUnitName()
    {
        var totalRarity = UnitPrefabs.Sum(u => u.GetComponent<Unit>().Rarity);
        var rarityThreshold = UnityEngine.Random.Range(0, totalRarity);

        int curRarityCount = 0;
        int curIndex = -1;
        Unit curUnit = null;

        // <= so a roll of 0 still picks the first unit (with < it returned null).
        while (curRarityCount <= rarityThreshold)
        {
            curIndex++;
            curUnit = UnitPrefabs[curIndex].GetComponent<Unit>();
            curRarityCount += curUnit.Rarity;
        }

        return curUnit.Name;
    }
}
