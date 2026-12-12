using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>Resources/Balance/towers.json: parsing, lookups and validation.</summary>
    public class TowerCatalogTests
    {
        const string TwoLevels =
            "{\"sellRefund\":0.5,\"towers\":[{\"name\":\"T\",\"cost\":40,\"levels\":[" +
            "{\"power\":10,\"attackSpeed\":1.0,\"range\":8,\"upgradeCost\":0}," +
            "{\"power\":15,\"attackSpeed\":0.8,\"range\":9,\"upgradeCost\":25}]}]}";

        [Test]
        public void ParsesJsonAndLooksUpTowersAndLevels()
        {
            var c = TowerCatalog.FromJson(TwoLevels);

            Assert.AreEqual(0.5f, c.sellRefund);
            Assert.AreEqual(40, c.Cost("T"));
            Assert.AreEqual(0, c.Cost("missing"));
            Assert.IsNull(c.Get("missing"));

            var def = c.Get("T");
            Assert.AreEqual(2, def.MaxLevel);
            Assert.IsTrue(def.HasLevel(1));
            Assert.IsTrue(def.HasLevel(2));
            Assert.IsFalse(def.HasLevel(3));
            Assert.IsFalse(def.HasLevel(0));

            Assert.AreEqual(10f, def.AtLevel(1).power);
            Assert.AreEqual(0.8f, def.AtLevel(2).attackSpeed);
            Assert.AreEqual(9f, def.AtLevel(2).range);
            Assert.IsNull(def.AtLevel(3));

            Assert.AreEqual(0, def.UpgradeCostTo(1));
            Assert.AreEqual(25, def.UpgradeCostTo(2));
            Assert.AreEqual(0, def.UpgradeCostTo(3), "no such level: nothing to pay");
        }

        [Test]
        public void SellValueIsTheRefundShareRoundedDown()
        {
            var c = TowerCatalog.FromJson(TwoLevels); // 50%
            Assert.AreEqual(0, c.SellValue(0));
            Assert.AreEqual(32, c.SellValue(65), "32.5 rounds down");
            Assert.AreEqual(20, c.SellValue(40));
        }

        [Test]
        public void ValidAndEmptyCatalogs()
        {
            Assert.IsEmpty(TowerCatalog.FromJson(TwoLevels).Validate(new[] { "T" }));
            Assert.That(new TowerCatalog().Validate(null), Is.EqualTo(new[] { "no towers" }));
        }

        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[]}]}", "no levels")]
        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":-1,\"levels\":[{\"power\":1,\"attackSpeed\":1,\"range\":1}]}]}", "negative cost")]
        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[{\"power\":0,\"attackSpeed\":1,\"range\":1}]}]}", "power must be above 0")]
        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[{\"power\":1,\"attackSpeed\":0,\"range\":1}]}]}", "attackSpeed must be above 0")]
        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[{\"power\":1,\"attackSpeed\":1,\"range\":0}]}]}", "range must be above 0")]
        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[{\"power\":1,\"attackSpeed\":1,\"range\":1,\"upgradeCost\":5}]}]}", "level 1 cannot have an upgrade cost")]
        [TestCase("{\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[" +
                  "{\"power\":1,\"attackSpeed\":1,\"range\":1}," +
                  "{\"power\":2,\"attackSpeed\":1,\"range\":1}]}]}", "needs an upgrade cost above 0")]
        [TestCase("{\"sellRefund\":1.5,\"towers\":[{\"name\":\"T\",\"cost\":10,\"levels\":[{\"power\":1,\"attackSpeed\":1,\"range\":1}]}]}", "sellRefund must be between 0 and 1")]
        public void ValidationCatchesBadNumbers(string json, string expected)
        {
            var problems = TowerCatalog.FromJson(json).Validate(new[] { "T" });
            Assert.That(problems.Any(p => p.Contains(expected)), "expected a problem mentioning '" + expected + "', got: " + string.Join("; ", problems));
        }

        [Test]
        public void ValidationCatchesDuplicatesAndTowersWithNoPrefab()
        {
            var level = "\"levels\":[{\"power\":1,\"attackSpeed\":1,\"range\":1}]";
            var c = TowerCatalog.FromJson("{\"towers\":[" +
                "{\"name\":\"T\",\"cost\":1," + level + "}," +
                "{\"name\":\"T\",\"cost\":1," + level + "}," +
                "{\"name\":\"Ghost\",\"cost\":1," + level + "}]}");

            var problems = c.Validate(new[] { "T" });
            Assert.That(problems.Any(p => p.Contains("listed twice")), string.Join("; ", problems));
            Assert.That(problems.Any(p => p.Contains("Ghost") && p.Contains("no tower prefab")), string.Join("; ", problems));
        }

        [Test]
        public void ShippedCatalogIsValidAndPlayable()
        {
            var asset = Resources.Load<TextAsset>(TowerCatalog.ResourcePath);
            Assert.IsNotNull(asset, "Resources/Balance/towers.json missing");
            var c = TowerCatalog.FromJson(asset.text);

            // Every entry must match a tower prefab, and the buildable towers must be listed.
            var prefabTowers = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs 2.0/Towers" })
                .Select(g => AssetDatabase.GUIDToAssetPath(g))
                .Where(p => !p.Contains("/BACKUP/"))
                .Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p))
                .Select(go => go == null ? null : go.GetComponentInChildren<Tower>())
                .Where(t => t != null)
                .Select(t => t.name)
                .ToList();

            Assert.IsEmpty(c.Validate(prefabTowers));
            foreach (var tower in new[] { "Ballista", "Mystic" })
            {
                Assert.IsNotNull(c.Get(tower), tower + " is not in towers.json");
                Assert.Greater(c.Cost(tower), 0, tower + " costs nothing");
            }

            var economy = EconomySettings.FromJson(Resources.Load<TextAsset>(EconomySettings.ResourcePath).text);
            Assert.GreaterOrEqual(economy.startingGold, c.towers.Min(t => t.cost), "can't afford any tower at the start");

            // Upgrades must be worth buying: more damage per second and never cheap enough to be free.
            foreach (var def in c.towers)
                for (int level = 2; level <= def.MaxLevel; level++)
                {
                    var prev = def.AtLevel(level - 1);
                    var next = def.AtLevel(level);
                    Assert.Greater(next.power / next.attackSpeed, prev.power / prev.attackSpeed,
                        def.name + " level " + level + " is not an improvement");
                    Assert.Greater(next.upgradeCost, 0, def.name + " level " + level + " is free");
                }
        }
    }
}
