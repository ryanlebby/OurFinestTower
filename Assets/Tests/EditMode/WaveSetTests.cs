using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace OurFinestTower.Tests
{
    public class WaveSetTests
    {
        static List<string> UnitNamesFromPrefabs()
        {
            return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs 2.0/Units" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
                .Select(go => go.GetComponent<Unit>())
                .Where(u => u != null)
                .Select(u => u.Name)
                .ToList();
        }

        [Test]
        public void ParsesJson()
        {
            var set = WaveSet.FromJson(
                "{\"firstWaveDelay\":3,\"timeBetweenWaves\":4,\"waves\":[{\"groups\":[{\"unit\":\"A\",\"count\":2,\"interval\":0.5,\"delay\":1}]}]}");

            Assert.AreEqual(3f, set.firstWaveDelay);
            Assert.AreEqual(4f, set.timeBetweenWaves);
            Assert.AreEqual(1, set.waves.Count);
            var g = set.waves[0].groups[0];
            Assert.AreEqual("A", g.unit);
            Assert.AreEqual(2, g.count);
            Assert.AreEqual(0.5f, g.interval);
            Assert.AreEqual(1f, g.delay);
            Assert.AreEqual(2, set.waves[0].UnitCount);
        }

        [Test]
        public void MissingFieldsUseDefaults()
        {
            var set = WaveSet.FromJson("{\"waves\":[{\"groups\":[{\"unit\":\"A\"}]}]}");
            var g = set.waves[0].groups[0];
            Assert.AreEqual(1, g.count);
            Assert.AreEqual(1f, g.interval);
            Assert.AreEqual(0f, g.delay);
            Assert.AreEqual(5f, set.firstWaveDelay);
        }

        [Test]
        public void ValidateReportsProblems()
        {
            var set = WaveSet.FromJson(
                "{\"waves\":[{\"groups\":[{\"unit\":\"Ghost\",\"count\":0}]},{\"groups\":[]}]}");
            var problems = set.Validate(new[] { "HumanoidYellow" });

            Assert.That(problems, Has.Some.Contains("unknown unit 'Ghost'"));
            Assert.That(problems, Has.Some.Contains("count must be at least 1"));
            Assert.That(problems, Has.Some.Contains("wave 2: no groups"));
            Assert.That(new WaveSet().Validate(null), Has.Some.Contains("no waves"));
        }

        [Test]
        public void ShippedLevelWavesAreValid()
        {
            var set = WaveSet.LoadForLevel("hexGRidTest");
            Assert.IsNotNull(set, "Resources/Waves/hexGRidTest.json missing");

            var problems = set.Validate(UnitNamesFromPrefabs());
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
