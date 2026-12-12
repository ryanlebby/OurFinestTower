using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>Castle at 0 HP ends the game with a Defeat panel; Restart reloads a fresh game.</summary>
    public class DefeatTest
    {
        const string SceneName = "hexGRidTest";

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator CastleDestroyed_ShowsDefeat_AndRestartStartsFreshGame()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null; // let every Start() run

            var castle = Object.FindFirstObjectByType<PlayerBase>();
            var panel = Object.FindFirstObjectByType<GameOverPanel>();
            Assert.IsNotNull(castle, "no PlayerBase in scene");
            Assert.IsNotNull(panel, "GameOverPanel was not created");
            Assert.IsTrue(GameManager.Instance.IsPlaying);
            Assert.IsFalse(panel.IsShowing, "Defeat panel visible before defeat");

            castle.TakeDamage(castle.maxHealth);
            yield return null;

            Assert.AreEqual(0, castle.CurrentHealth);
            Assert.AreEqual(GameManager.GameState.Defeat, GameManager.Instance.State);
            Assert.AreEqual(0f, Time.timeScale, "time should be frozen after defeat");
            Assert.IsTrue(panel.IsShowing, "Defeat panel not shown");
            TestScreenshots.Capture("defeat.png");

            castle.TakeDamage(3); // hits after defeat are ignored
            Assert.AreEqual(0, castle.CurrentHealth);

            panel.RestartButton.onClick.Invoke(); // same as clicking Restart
            yield return null;
            yield return null; // scene reload completes on the next frame

            var newCastle = Object.FindFirstObjectByType<PlayerBase>();
            var newPanel = Object.FindFirstObjectByType<GameOverPanel>();
            Assert.AreNotSame(castle, newCastle, "scene was not reloaded");
            Assert.IsTrue(GameManager.Instance.IsPlaying);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(newCastle.maxHealth, newCastle.CurrentHealth);
            Assert.IsFalse(newPanel.IsShowing);
        }
    }
}
