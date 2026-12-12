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
                "{\"startingGold\":7,\"waveClearBonus\":2,\"towerCosts\":[{\"name\":\"T\",\"amount\":5}],\"killRewards\":[{\"name\":\"U\",\"amount\":3}]}");
            Assert.AreEqual(7, e.startingGold);
            Assert.AreEqual(2, e.waveClearBonus);
            Assert.AreEqual(5, e.TowerCost("T"));
            Assert.AreEqual(3, e.KillReward("U"));
            Assert.AreEqual(0, e.TowerCost("missing"));
            Assert.AreEqual(0, e.KillReward("missing"));
        }

        [Test]
        public void ShippedEconomyPricesEveryTowerAndRewardsEveryUnit()
        {
            var asset = Resources.Load<TextAsset>(EconomySettings.ResourcePath);
            Assert.IsNotNull(asset, "Resources/Balance/economy.json missing");
            var e = EconomySettings.FromJson(asset.text);

            foreach (var tower in new[] { "Ballista", "Mystic" })
                Assert.Greater(e.TowerCost(tower), 0, tower + " has no cost");

            var units = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs 2.0/Units/Humanoid" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<Unit>())
                .Where(u => u != null)
                .Select(u => u.Name)
                .ToList();
            Assert.IsNotEmpty(units);
            foreach (var unit in units)
                Assert.Greater(e.KillReward(unit), 0, unit + " has no kill reward");

            Assert.GreaterOrEqual(e.startingGold, e.towerCosts.Min(t => t.amount), "can't afford any tower at the start");
        }
    }
}
