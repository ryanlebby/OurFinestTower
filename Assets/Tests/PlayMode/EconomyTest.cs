using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>Gold: starting gold, tower costs, kill rewards and the tower buttons.</summary>
    public class EconomyTest
    {
        const string SceneName = "hexGRidTest";

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TowersCostGold_KillsEarnGold_ButtonsShowCosts()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var gm = GameManager.Instance;
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            var freeBases = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None).Where(b => !b.HasTower).ToList();
            int ballista = PlaceTower.TowerCost("Ballista");
            int mystic = PlaceTower.TowerCost("Mystic");

            Assert.AreEqual(gm.Economy.startingGold, gm.Gold);
            Assert.Greater(ballista, 0);
            Assert.Greater(mystic, 0);
            Assert.GreaterOrEqual(freeBases.Count, 3);

            // The build options show their cost. They only come to life once the menu is open.
            var menu = Object.FindFirstObjectByType<RadialMenu>();
            menu.OpenFor(freeBases[0]);
            yield return null; // TowerButtonCost.Start
            var buttons = Object.FindObjectsByType<TowerButtonCost>(FindObjectsSortMode.None).ToArray();
            Assert.That(buttons.Select(b => b.TowerName), Is.EquivalentTo(new[] { "Ballista", "Fire", "Mystic" }));
            Assert.AreEqual(ballista + "g", buttons.First(b => b.TowerName == "Ballista").CostLabel.text);
            menu.Close();

            // Buying a tower spends its cost; a base holds one tower.
            int before = gm.Gold;
            Assert.IsTrue(placer.TryPlaceTower("Ballista", freeBases[0]));
            Assert.AreEqual(before - ballista, gm.Gold);
            Assert.IsTrue(freeBases[0].HasTower);
            Assert.IsFalse(placer.TryPlaceTower("Ballista", freeBases[0]), "placed two towers on one base");

            // Can't buy what you can't afford, and nothing is spent.
            while (gm.CanAfford(ballista))
                Assert.IsTrue(placer.TryPlaceTower("Ballista", freeBases.First(b => !b.HasTower)));
            int broke = gm.Gold;
            Assert.IsFalse(placer.TryPlaceTower("Ballista", freeBases.First(b => !b.HasTower)));
            Assert.AreEqual(broke, gm.Gold);
            // Reopen the menu: the options only refresh while they are showing.
            menu.OpenFor(freeBases.First(b => !b.HasTower));
            yield return null;
            Assert.IsFalse(buttons.First(b => b.TowerName == "Ballista").GetComponent<UnityEngine.UI.Button>().interactable,
                "the Ballista option should be disabled when unaffordable");
            TestScreenshots.Capture("economy.png");
            menu.Close();

            // Killing a unit pays its reward once.
            spawner.SpawnUnit("HumanoidYellow");
            var unit = gm.ActiveUnits.Last();
            int reward = gm.Economy.KillReward("HumanoidYellow");
            Assert.Greater(reward, 0);
            before = gm.Gold;
            unit.TakeDamage(unit.MaxHealth * 10f);
            unit.TakeDamage(unit.MaxHealth * 10f); // already dead: no second reward
            Assert.AreEqual(before + reward, gm.Gold);

            // A unit that reaches the castle pays nothing.
            spawner.SpawnUnit("HumanoidYellow");
            before = gm.Gold;
            gm.ActiveUnits.Last().ReachedEnd();
            Assert.AreEqual(before, gm.Gold);
        }
    }
}
