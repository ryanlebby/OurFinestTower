using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A run of identical units within a wave.</summary>
[Serializable]
public class WaveGroup
{
    public string unit;          // Unit.Name, e.g. "HumanoidYellow"
    public int count = 1;
    public float interval = 1f;  // seconds between units in this group
    public float delay = 0f;     // seconds to wait before this group starts
}

[Serializable]
public class Wave
{
    public List<WaveGroup> groups = new List<WaveGroup>();

    public int UnitCount
    {
        get
        {
            int n = 0;
            foreach (var g in groups) n += g.count;
            return n;
        }
    }
}

/// <summary>
/// The waves for one level, loaded from Resources/Waves/&lt;scene name&gt;.json.
/// Groups in a wave spawn one after another. The next wave's countdown starts
/// once the field is clear; clearing the last wave wins the level.
/// </summary>
[Serializable]
public class WaveSet
{
    public const string ResourceFolder = "Waves";

    public float firstWaveDelay = 5f;
    public float timeBetweenWaves = 8f;
    public List<Wave> waves = new List<Wave>();

    public static WaveSet FromJson(string json)
    {
        return JsonUtility.FromJson<WaveSet>(json);
    }

    /// <summary>Loads Resources/Waves/&lt;levelName&gt;.json, or returns null if there is none.</summary>
    public static WaveSet LoadForLevel(string levelName)
    {
        var asset = Resources.Load<TextAsset>(ResourceFolder + "/" + levelName);
        return asset == null ? null : FromJson(asset.text);
    }

    /// <summary>Returns a list of problems (empty if the set is valid).</summary>
    public List<string> Validate(ICollection<string> knownUnitNames)
    {
        var problems = new List<string>();
        if (waves == null || waves.Count == 0)
        {
            problems.Add("no waves");
            return problems;
        }

        for (int w = 0; w < waves.Count; w++)
        {
            var wave = waves[w];
            if (wave.groups == null || wave.groups.Count == 0)
                problems.Add(string.Format("wave {0}: no groups", w + 1));
            else
                for (int g = 0; g < wave.groups.Count; g++)
                {
                    var group = wave.groups[g];
                    var where = string.Format("wave {0} group {1}", w + 1, g + 1);
                    if (knownUnitNames != null && !knownUnitNames.Contains(group.unit))
                        problems.Add(string.Format("{0}: unknown unit '{1}'", where, group.unit));
                    if (group.count < 1) problems.Add(where + ": count must be at least 1");
                    if (group.interval < 0 || group.delay < 0) problems.Add(where + ": negative time");
                }
        }
        return problems;
    }
}
