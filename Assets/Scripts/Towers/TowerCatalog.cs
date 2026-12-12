using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One upgrade level of a tower. attackSpeed is the gap between shots, so lower is faster.</summary>
[Serializable]
public class TowerLevel
{
    public float power;
    public float attackSpeed;
    public float range;

    /// <summary>What it costs to reach this level. 0 on level 1, which is included in the build cost.</summary>
    public int upgradeCost;
}

[Serializable]
public class TowerDef
{
    public string name;
    public int cost;
    public List<TowerLevel> levels = new List<TowerLevel>();

    public int MaxLevel { get { return levels == null ? 0 : levels.Count; } }

    public bool HasLevel(int level)
    {
        return level >= 1 && level <= MaxLevel;
    }

    /// <summary>The stats at this level (1-based), or null if the tower has no such level.</summary>
    public TowerLevel AtLevel(int level)
    {
        return HasLevel(level) ? levels[level - 1] : null;
    }

    /// <summary>The price of upgrading to this level, or 0 if there is no such level.</summary>
    public int UpgradeCostTo(int level)
    {
        var l = AtLevel(level);
        return l == null ? 0 : l.upgradeCost;
    }
}

/// <summary>
/// What towers cost and what they do, loaded from Resources/Balance/towers.json.
/// Changing a number there changes the game; the prefabs' own values are only a fallback
/// for towers the file does not mention.
/// </summary>
[Serializable]
public class TowerCatalog
{
    public const string ResourcePath = "Balance/towers";

    /// <summary>Share of everything spent on a tower that selling it pays back.</summary>
    public float sellRefund = 0.7f;

    public List<TowerDef> towers = new List<TowerDef>();

    public static TowerCatalog FromJson(string json)
    {
        return JsonUtility.FromJson<TowerCatalog>(json);
    }

    /// <summary>The shipped catalog, or an empty one (towers keep their prefab values) if the file is missing.</summary>
    public static TowerCatalog Load()
    {
        var asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset != null)
            return FromJson(asset.text);

        Debug.LogWarning("No Resources/" + ResourcePath + ".json; towers keep their prefab stats and cost nothing.");
        return new TowerCatalog();
    }

    /// <summary>The tower's entry, or null if the catalog does not list it.</summary>
    public TowerDef Get(string towerName)
    {
        if (towers == null)
            return null;

        foreach (var def in towers)
            if (def.name == towerName)
                return def;

        return null;
    }

    public int Cost(string towerName)
    {
        var def = Get(towerName);
        return def == null ? 0 : def.cost;
    }

    /// <summary>Gold back for a tower that cost totalSpent in all, rounded down.</summary>
    public int SellValue(int totalSpent)
    {
        return Mathf.FloorToInt(totalSpent * sellRefund);
    }

    /// <summary>Returns a list of problems (empty if the catalog is valid).</summary>
    public List<string> Validate(ICollection<string> knownTowerNames)
    {
        var problems = new List<string>();

        if (towers == null || towers.Count == 0)
        {
            problems.Add("no towers");
            return problems;
        }

        if (sellRefund < 0f || sellRefund > 1f)
            problems.Add("sellRefund must be between 0 and 1");

        var seen = new List<string>();
        foreach (var def in towers)
        {
            if (string.IsNullOrEmpty(def.name))
            {
                problems.Add("a tower has no name");
                continue;
            }

            if (seen.Contains(def.name))
                problems.Add(def.name + ": listed twice");
            seen.Add(def.name);

            if (knownTowerNames != null && !knownTowerNames.Contains(def.name))
                problems.Add(def.name + ": no tower prefab with that name");

            if (def.cost < 0)
                problems.Add(def.name + ": negative cost");

            if (def.MaxLevel == 0)
            {
                problems.Add(def.name + ": no levels");
                continue;
            }

            for (int i = 0; i < def.levels.Count; i++)
            {
                var level = def.levels[i];
                var where = string.Format("{0} level {1}", def.name, i + 1);

                if (level.power <= 0f) problems.Add(where + ": power must be above 0");
                if (level.attackSpeed <= 0f) problems.Add(where + ": attackSpeed must be above 0");
                if (level.range <= 0f) problems.Add(where + ": range must be above 0");

                if (i == 0 && level.upgradeCost != 0)
                    problems.Add(where + ": level 1 cannot have an upgrade cost (it is the build cost)");
                if (i > 0 && level.upgradeCost <= 0)
                    problems.Add(where + ": needs an upgrade cost above 0");
            }
        }

        return problems;
    }
}
