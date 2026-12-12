using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>Resources/Levels/levels.json and the saved progress (M-016).</summary>
    public class LevelCatalogTests
    {
        const string TwoLevels =
            "{\"levels\":[" +
            "{\"id\":\"a\",\"scene\":\"SceneA\",\"title\":\"First\",\"blurb\":\"one\"}," +
            "{\"id\":\"b\",\"scene\":\"SceneB\",\"title\":\"Second\",\"blurb\":\"two\",\"startingGold\":200}]}";

        [TearDown]
        public void TearDown()
        {
            Progress.ResetAll(LevelCatalog.FromJson(TwoLevels));
        }

        [Test]
        public void ParsesJsonAndWalksTheOrder()
        {
            var c = LevelCatalog.FromJson(TwoLevels);

            Assert.AreEqual(2, c.Count);
            Assert.AreEqual("First", c.Get("a").title);
            Assert.AreEqual(200, c.Get("b").startingGold);
            Assert.AreEqual(0, c.Get("a").startingGold, "0 means: use the economy's figure");
            Assert.IsNull(c.Get("missing"));

            Assert.AreEqual("b", c.ForScene("SceneB").id);
            Assert.IsNull(c.ForScene("Nowhere"));

            Assert.AreEqual(0, c.IndexOf("a"));
            Assert.AreEqual(-1, c.IndexOf("missing"));
            Assert.AreEqual("b", c.Next("a").id);
            Assert.IsNull(c.Next("b"), "the last level has nothing after it");
        }

        [TestCase("{\"levels\":[]}", "no levels")]
        [TestCase("{\"levels\":[{\"id\":\"a\",\"title\":\"T\"}]}", "no scene")]
        [TestCase("{\"levels\":[{\"id\":\"a\",\"scene\":\"S\"}]}", "no title")]
        [TestCase("{\"levels\":[{\"id\":\"a\",\"scene\":\"S\",\"title\":\"T\"},{\"id\":\"a\",\"scene\":\"S2\",\"title\":\"T2\"}]}", "listed twice")]
        [TestCase("{\"levels\":[{\"id\":\"a\",\"scene\":\"S\",\"title\":\"T\",\"startingGold\":-5}]}", "negative starting gold")]
        public void ValidationCatchesBadLevels(string json, string expected)
        {
            var problems = LevelCatalog.FromJson(json).Validate();
            Assert.That(problems.Any(p => p.Contains(expected)), string.Join("; ", problems));
        }

        [Test]
        public void WinningALevelUnlocksTheNextOneAndKeepsTheBestResult()
        {
            var c = LevelCatalog.FromJson(TwoLevels);
            Progress.ResetAll(c);

            Assert.IsTrue(Progress.IsUnlocked(c, "a"), "the first level is always open");
            Assert.IsFalse(Progress.IsUnlocked(c, "b"));
            Assert.IsFalse(Progress.HasWon("a"));
            Assert.AreEqual(0, Progress.BestHealth("a"));

            Progress.MarkWon("a", 6);
            Assert.IsTrue(Progress.HasWon("a"));
            Assert.IsTrue(Progress.IsUnlocked(c, "b"), "winning the first should open the second");
            Assert.AreEqual(6, Progress.BestHealth("a"));

            Progress.MarkWon("a", 3);
            Assert.AreEqual(6, Progress.BestHealth("a"), "a worse run should not replace the best");
            Progress.MarkWon("a", 9);
            Assert.AreEqual(9, Progress.BestHealth("a"));

            Progress.ResetAll(c);
            Assert.IsFalse(Progress.HasWon("a"));
            Assert.IsFalse(Progress.IsUnlocked(c, "b"));
        }

        [Test]
        public void ShippedLevelsAreValidAndTheirScenesAreInTheBuild()
        {
            var asset = Resources.Load<TextAsset>(LevelCatalog.ResourcePath);
            Assert.IsNotNull(asset, "Resources/Levels/levels.json missing");
            var c = LevelCatalog.FromJson(asset.text);

            Assert.IsEmpty(c.Validate());
            Assert.Greater(c.Count, 0);

            var inBuild = UnityEditor.EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))
                .ToList();

            Assert.That(inBuild, Does.Contain(GameManager.MainMenuScene), "the main menu is not in the build");
            Assert.AreEqual(GameManager.MainMenuScene, inBuild.First(), "the game should open on the main menu");

            foreach (var level in c.levels)
            {
                Assert.That(inBuild, Does.Contain(level.scene), level.id + "'s scene is not in the build");
                Assert.IsNotNull(Resources.Load<TextAsset>("Waves/" + level.scene), level.id + " has no wave file");
            }
        }
    }
}
