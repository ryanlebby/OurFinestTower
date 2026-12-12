using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>Every level in the catalog loads and can be played (M-016).</summary>
    public class LevelsTest
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator EveryLevelLoadsAndCanBeHeld()
        {
            var catalog = LevelCatalog.Load();
            Assert.Greater(catalog.Count, 0, "no levels");

            foreach (var level in catalog.levels)
            {
                yield return SceneManager.LoadSceneAsync(level.scene);
                yield return null;

                var gm = GameManager.Instance;
                var spawner = Object.FindFirstObjectByType<UnitSpawner>();
                var castle = Object.FindFirstObjectByType<PlayerBase>();
                var bases = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None);

                Assert.IsNotNull(gm, level.scene + ": no GameManager");
                Assert.IsNotNull(spawner, level.scene + ": no spawner");
                Assert.IsNotNull(castle, level.scene + ": no castle");
                Assert.AreEqual(level.id, gm.Level.id, level.scene + ": wrong catalog entry");
                Assert.IsTrue(spawner.WaveMode, level.scene + ": no wave file");
                Assert.GreaterOrEqual(spawner.TotalWaves, 5, level.scene + ": too few waves");
                Assert.GreaterOrEqual(bases.Count(b => !b.HasTower), 6, level.scene + ": too few tower bases");
                Assert.Greater(spawner.Path.Length, 1, level.scene + ": the path has no length");

                int expectedGold = level.startingGold > 0 ? level.startingGold : gm.Economy.startingGold;
                Assert.AreEqual(expectedGold, gm.Gold, level.scene + ": wrong starting gold");

                // A unit walks the whole path to the castle, fast-forwarded. No towers yet:
                // one would shoot the walker before it could prove the path joins up.
                Time.timeScale = 8f;
                spawner.SpawnUnit("HumanoidYellow");
                var walker = gm.ActiveUnits.Last();
                int health = castle.CurrentHealth;

                float start = Time.realtimeSinceStartup;
                while (walker.IsAlive && castle.CurrentHealth == health && Time.realtimeSinceStartup - start < 25f)
                    yield return null;

                Time.timeScale = 1f;
                Assert.IsTrue(walker.IsAlive || castle.CurrentHealth < health,
                    level.scene + ": the walker died with nothing shooting at it");
                Assert.Less(castle.CurrentHealth, health,
                    level.scene + ": a unit never reached the castle, so the path does not join up");

                // A tower can be built on the first free base.
                var placer = Object.FindFirstObjectByType<PlaceTower>();
                gm.AddGold(500);
                Assert.IsTrue(placer.TryPlaceTower("Ballista", bases.First(b => !b.HasTower)),
                    level.scene + ": could not build a tower");
                yield return null;
                TestScreenshots.Capture(level.scene + ".png");
            }
        }
    }
}
