using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One level: which scene it is, and how it is described in the menu.</summary>
[Serializable]
public class LevelDef
{
    public string id;
    public string scene;
    public string title;
    public string blurb;

    /// <summary>Gold to start this level with. 0 means "use the figure in economy.json".</summary>
    public int startingGold;

    /// <summary>
    /// How tough this level's enemies become by its last wave, as a multiple of their prefab
    /// health; the first wave is always at 1 and the waves between ramp evenly. 0 or 1 leaves
    /// them alone. This is the dial that makes a later level harder: once the board is full of
    /// maxed towers, sending more units changes nothing, but tougher ones still get through.
    /// </summary>
    public float enemyHealthScale;

    /// <summary>The health multiplier to actually use, with the unset value read as 1.</summary>
    public float HealthScale { get { return enemyHealthScale > 0f ? enemyHealthScale : 1f; } }
}

/// <summary>The levels and their order, from Resources/Levels/levels.json.</summary>
[Serializable]
public class LevelCatalog
{
    public const string ResourcePath = "Levels/levels";

    public List<LevelDef> levels = new List<LevelDef>();

    public static LevelCatalog FromJson(string json)
    {
        return JsonUtility.FromJson<LevelCatalog>(json);
    }

    public static LevelCatalog Load()
    {
        var asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset != null)
            return FromJson(asset.text);

        Debug.LogWarning("No Resources/" + ResourcePath + ".json; the menu will have no levels.");
        return new LevelCatalog();
    }

    public int Count { get { return levels == null ? 0 : levels.Count; } }

    public LevelDef Get(string id)
    {
        if (levels == null)
            return null;

        foreach (var level in levels)
            if (level.id == id)
                return level;

        return null;
    }

    /// <summary>The level that uses this scene, or null.</summary>
    public LevelDef ForScene(string sceneName)
    {
        if (levels == null)
            return null;

        foreach (var level in levels)
            if (level.scene == sceneName)
                return level;

        return null;
    }

    public int IndexOf(string id)
    {
        for (int i = 0; i < Count; i++)
            if (levels[i].id == id)
                return i;
        return -1;
    }

    /// <summary>The level after this one, or null if it is the last.</summary>
    public LevelDef Next(string id)
    {
        int index = IndexOf(id);
        return index >= 0 && index + 1 < Count ? levels[index + 1] : null;
    }

    /// <summary>Returns a list of problems (empty if the catalog is valid).</summary>
    public List<string> Validate()
    {
        var problems = new List<string>();
        if (Count == 0)
        {
            problems.Add("no levels");
            return problems;
        }

        var seen = new List<string>();
        foreach (var level in levels)
        {
            if (string.IsNullOrEmpty(level.id)) problems.Add("a level has no id");
            else if (seen.Contains(level.id)) problems.Add(level.id + ": listed twice");
            else seen.Add(level.id);

            if (string.IsNullOrEmpty(level.scene)) problems.Add(level.id + ": no scene");
            if (string.IsNullOrEmpty(level.title)) problems.Add(level.id + ": no title");
            if (level.startingGold < 0) problems.Add(level.id + ": negative starting gold");
        }
        return problems;
    }
}

/// <summary>
/// What the player has finished, kept in PlayerPrefs so it survives closing the game.
/// A level is unlocked once the one before it has been won; the first is always open.
/// </summary>
public static class Progress
{
    const string WonKey = "OFT.won.";
    const string BestKey = "OFT.best.";

    public static bool HasWon(string levelId)
    {
        return !string.IsNullOrEmpty(levelId) && PlayerPrefs.GetInt(WonKey + levelId, 0) == 1;
    }

    /// <summary>The most health left over any winning run of this level, or 0.</summary>
    public static int BestHealth(string levelId)
    {
        return string.IsNullOrEmpty(levelId) ? 0 : PlayerPrefs.GetInt(BestKey + levelId, 0);
    }

    public static void MarkWon(string levelId, int healthLeft)
    {
        if (string.IsNullOrEmpty(levelId))
            return;

        PlayerPrefs.SetInt(WonKey + levelId, 1);
        if (healthLeft > BestHealth(levelId))
            PlayerPrefs.SetInt(BestKey + levelId, healthLeft);
        PlayerPrefs.Save();
    }

    public static bool IsUnlocked(LevelCatalog catalog, string levelId)
    {
        if (catalog == null)
            return true;

        int index = catalog.IndexOf(levelId);
        if (index <= 0)
            return true; // the first level, or one not in the catalog

        return HasWon(catalog.levels[index - 1].id);
    }

    /// <summary>Forgets everything (used by the tests, and handy for a fresh play-through).</summary>
    public static void ResetAll(LevelCatalog catalog)
    {
        if (catalog == null)
            return;

        foreach (var level in catalog.levels)
        {
            PlayerPrefs.DeleteKey(WonKey + level.id);
            PlayerPrefs.DeleteKey(BestKey + level.id);
        }
        PlayerPrefs.Save();
    }
}
