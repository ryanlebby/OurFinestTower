using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>Main menu, level select, pause and the speed button (M-016).</summary>
    public class MenuFlowTest
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator MainMenuListsTheLevelsAndStartsOne()
        {
            yield return SceneManager.LoadSceneAsync(GameManager.MainMenuScene);
            yield return null;

            var menu = Object.FindFirstObjectByType<MainMenu>();
            Assert.IsNotNull(menu, "the main menu scene has no MainMenu");
            Assert.AreEqual(menu.Catalog.Count, menu.LevelButtons.Length, "one button per level");
            Assert.IsNotNull(menu.QuitButton);

            var first = menu.Catalog.levels[0];
            Progress.ResetAll(menu.Catalog);
            menu.Build();
            yield return null;

            Assert.IsTrue(menu.LevelButtons[0].interactable, "the first level is always open");
            for (int i = 1; i < menu.LevelButtons.Length; i++)
                Assert.IsFalse(menu.LevelButtons[i].interactable, "later levels start locked");
            TestScreenshots.Capture("mainmenu.png");

            // Starting the first level loads its scene.
            menu.LevelButtons[0].onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(first.scene, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(GameManager.Instance.Level, "the level does not know its catalog entry");
            Assert.AreEqual(first.id, GameManager.Instance.Level.id);
        }

        [UnityTest]
        public IEnumerator WinningMarksProgressAndOffersWhatComesNext()
        {
            yield return SceneManager.LoadSceneAsync("Level_01");
            yield return null;

            var gm = GameManager.Instance;
            Progress.ResetAll(gm.Levels);
            Assert.IsFalse(Progress.HasWon(gm.Level.id));

            var castle = Object.FindFirstObjectByType<PlayerBase>();
            gm.TriggerVictory();
            yield return null;

            Assert.IsTrue(Progress.HasWon(gm.Level.id), "a win should be remembered");
            Assert.AreEqual(castle.CurrentHealth, Progress.BestHealth(gm.Level.id));

            var panel = Object.FindFirstObjectByType<GameOverPanel>();
            Assert.IsTrue(panel.IsShowing);
            Assert.IsNotNull(panel.MenuButton, "there is no way back to the menu");
            // The last level has nothing after it, so the button only shows when there is one.
            Assert.AreEqual(panel.NextLevel() != null, panel.NextLevelButton.gameObject.activeSelf);
            TestScreenshots.Capture("victory-next.png");

            Progress.ResetAll(gm.Levels);
        }

        [UnityTest]
        public IEnumerator PauseStopsTheClockAndTheSpeedButtonDoublesIt()
        {
            yield return SceneManager.LoadSceneAsync("Level_01");
            yield return null;

            var pause = Object.FindFirstObjectByType<PauseMenu>();
            var speed = Object.FindFirstObjectByType<SpeedButton>();
            Assert.IsNotNull(pause, "no pause menu");
            Assert.IsNotNull(speed, "no speed button");

            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual("x1", speed.Label.text);

            speed.Toggle();
            Assert.AreEqual(2f, Time.timeScale, "the speed button should double the clock");
            Assert.AreEqual("x2", speed.Label.text);

            pause.Pause();
            Assert.IsTrue(pause.IsShowing);
            Assert.AreEqual(0f, Time.timeScale, "pausing should stop the clock");
            TestScreenshots.Capture("paused.png");

            pause.Resume();
            Assert.IsFalse(pause.IsShowing);
            Assert.AreEqual(2f, Time.timeScale, "resuming should return to the chosen speed");

            speed.Toggle();
            Assert.AreEqual(1f, Time.timeScale);

            // The game being over wins over the speed button.
            GameManager.Instance.TriggerDefeat();
            yield return null;
            speed.SetSpeed(2f);
            Assert.AreEqual(0f, Time.timeScale, "a finished game should stay stopped");
        }
    }
}
