using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    public class RadialMenuTest
    {
        const string SceneName = "hexGRidTest";

        [UnityTest]
        public IEnumerator OpenOnFreeBase_ChoosingATowerBuildsItThere()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;
            yield return null; // RadialMenu.Start builds the options

            var menu = Object.FindFirstObjectByType<RadialMenu>();
            Assert.IsNotNull(menu, "RadialMenu was not created");
            Assert.That(menu.Options.Select(o => o.name), Is.EquivalentTo(new[] { "Btn_Ballista", "Btn_Fire", "Btn_Mystic" }));
            Assert.IsFalse(menu.IsOpen);

            // Pick a base near the middle of the screen so the screenshot shows the ring.
            var cam = Camera.main;
            var towerBase = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None)
                .Where(b => !b.HasTower)
                .OrderBy(b => Vector2.Distance(cam.WorldToViewportPoint(b.Position), new Vector2(0.55f, 0.45f)))
                .First();

            menu.OpenFor(towerBase);
            yield return null;
            yield return null; // TowerButtonCost.Start adds the cost labels
            Assert.IsTrue(menu.IsOpen);
            TestScreenshots.Capture("radial.png");

            int gold = GameManager.Instance.Gold;
            menu.Options.First(o => o.name == "Btn_Mystic").onClick.Invoke();
            Assert.IsTrue(towerBase.HasTower, "tower not built");
            Assert.AreEqual(gold - PlaceTower.TowerCost("Mystic"), GameManager.Instance.Gold);
            Assert.IsFalse(menu.IsOpen, "menu should close after building");

            // Choosing with nothing open does nothing.
            gold = GameManager.Instance.Gold;
            menu.Choose("Ballista");
            Assert.AreEqual(gold, GameManager.Instance.Gold);
        }
    }
}
