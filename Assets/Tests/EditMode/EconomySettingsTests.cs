using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OurFinestTower.Tests
{
    public class EconomySettingsTests
    {
        [Test]
        public void ParsesJsonAndLooksUpAmounts()
        {
            var e = EconomySettings.FromJson(
                "{\"startingGold\":7,\"waveClearBonus\":2,\"killRewards\":[{\"name\":\"U\",\"amount\":3}]}");
            Assert.AreEqual(7, e.startingGold);
            Assert.AreEqual(2, e.waveClearBonus);
            Assert.AreEqual(3, e.KillReward("U"));
            Assert.AreEqual(0, e.KillReward("missing"));
        }

        [Test]
        public void ShippedEconomyRewardsEveryUnit()
        {
            var asset = Resources.Load<TextAsset>(EconomySettings.ResourcePath);
            Assert.IsNotNull(asset, "Resources/Balance/economy.json missing");
            var e = EconomySettings.FromJson(asset.text);

            var units = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs 2.0/Units/Humanoid" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<Unit>())
                .Where(u => u != null)
                .Select(u => u.Name)
                .ToList();
            Assert.IsNotEmpty(units);
            foreach (var unit in units)
                Assert.Greater(e.KillReward(unit), 0, unit + " has no kill reward");

            Assert.Greater(e.startingGold, 0, "no starting gold"); // tower prices: see TowerCatalogTests
        }
    }
}
