using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>Wave mode: clearing every wave wins; units that reach the castle cost HP and leave the field.</summary>
    public class WaveTest
    {
        const string SceneName = "hexGRidTest";

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        static WaveSet TinyWaves(int waves, int unitsPerWave)
        {
            var set = new WaveSet { firstWaveDelay = 0.2f, timeBetweenWaves = 0.3f };
            for (int i = 0; i < waves; i++)
            {
                var wave = new Wave();
                wave.groups.Add(new WaveGroup { unit = "HumanoidYellow", count = unitsPerWave, interval = 0.1f });
                set.waves.Add(wave);
            }
            return set;
        }

        IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null; // let every Start() run
        }

        [UnityTest]
        public IEnumerator SceneLoadsItsWaveFile()
        {
            yield return LoadScene();
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            Assert.IsTrue(spawner.WaveMode, "Resources/Waves/hexGRidTest.json was not loaded");
            Assert.Greater(spawner.TotalWaves, 0);
            Assert.IsTrue(Object.FindFirstObjectByType<WaveDisplay>().gameObject.activeSelf, "wave HUD hidden");
        }

        [UnityTest]
        public IEnumerator ClearingAllWaves_ShowsVictory()
        {
            yield return LoadScene();
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            var hud = Object.FindFirstObjectByType<WaveDisplay>();
            spawner.StartWaves(TinyWaves(waves: 2, unitsPerWave: 3));

            // Act as perfect towers: kill every unit as soon as it appears.
            int killed = 0;
            float start = Time.realtimeSinceStartup;
            while (GameManager.Instance.IsPlaying && Time.realtimeSinceStartup - start < 20f)
            {
                foreach (var unit in GameManager.Instance.ActiveUnits.ToList())
                {
                    unit.TakeDamage(unit.MaxHealth * 10f);
                    killed++;
                }
                yield return null;
            }

            Assert.AreEqual(GameManager.GameState.Victory, GameManager.Instance.State, "no victory within 20 s");
            Assert.AreEqual(6, killed);
            Assert.AreEqual(2, spawner.CurrentWave);
            Assert.AreEqual("Wave 2 / 2", hud.WaveLabel.text);

            var panel = Object.FindFirstObjectByType<GameOverPanel>();
            Assert.IsTrue(panel.IsShowing);
            Assert.AreEqual("VICTORY", panel.Title.text);
            Assert.AreEqual("Play Again", panel.ButtonLabel.text);
            TestScreenshots.Capture("victory.png");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator UnitThatReachesCastle_CostsOneHP_AndLeavesField()
        {
            yield return LoadScene();
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            var castle = Object.FindFirstObjectByType<PlayerBase>();
            spawner.StartWaves(TinyWaves(waves: 1, unitsPerWave: 1));

            Time.timeScale = 4f; // no towers are placed, so the unit walks the whole path
            float start = Time.realtimeSinceStartup;
            while (GameManager.Instance.IsPlaying && Time.realtimeSinceStartup - start < 60f)
                yield return null;

            Assert.AreEqual(GameManager.GameState.Victory, GameManager.Instance.State,
                "the unit never left the field (it should hit the castle or reach the path end)");
            Assert.AreEqual(castle.maxHealth - 1, castle.CurrentHealth);
            Assert.AreEqual(0, GameManager.Instance.ActiveUnits.Count);
        }
    }
}
