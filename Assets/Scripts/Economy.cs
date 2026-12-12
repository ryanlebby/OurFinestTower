using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NamedAmount
{
    public string name;
    public int amount;
}

/// <summary>
/// Gold rules, loaded from Resources/Balance/economy.json: starting gold,
/// gold per kill (by Unit.Name) and the bonus for clearing a wave.
/// Tower prices live in Resources/Balance/towers.json (see TowerCatalog).
/// </summary>
[Serializable]
public class EconomySettings
{
    public const string ResourcePath = "Balance/economy";

    public int startingGold = 100;
    public int waveClearBonus = 0;
    public List<NamedAmount> killRewards = new List<NamedAmount>();

    public static EconomySettings FromJson(string json)
    {
        return JsonUtility.FromJson<EconomySettings>(json);
    }

    /// <summary>The shipped settings, or "everything free, nothing earned" if the file is missing.</summary>
    public static EconomySettings Load()
    {
        var asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset != null)
            return FromJson(asset.text);

        Debug.LogWarning("No Resources/" + ResourcePath + ".json; towers are free.");
        return new EconomySettings { startingGold = 0 };
    }

    public int KillReward(string unitName)
    {
        return Find(killRewards, unitName);
    }

    static int Find(List<NamedAmount> list, string name)
    {
        foreach (var entry in list)
            if (entry.name == name)
                return entry.amount;
        return 0;
    }
}
