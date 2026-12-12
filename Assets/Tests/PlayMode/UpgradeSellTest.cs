using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>Upgrading and selling towers, through TowerActions and through the radial menu (M-014).</summary>
    public class UpgradeSellTest
    {
        const string SceneName = "hexGRidTest";

        TowerBase FreeBase()
        {
            return Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None).First(b => !b.HasTower);
        }

        TowerBase PlaceOn(TowerBase towerBase, string towerName)
        {
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            GameManager.Instance.AddGold(1000); // enough to build and upgrade whatever the test needs
            Assert.IsTrue(placer.TryPlaceTower(towerName, towerBase), "could not place a " + towerName);
            Assert.IsTrue(towerBase.HasTower);
            Assert.IsNotNull(towerBase.Tower, "the base must know its tower");
            return towerBase;
        }

        [UnityTest]
        public IEnumerator UpgradingCostsGoldAndRaisesTheTowersStats()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var gm = GameManager.Instance;
            var def = gm.Towers.Get("Ballista");
            var towerBase = PlaceOn(FreeBase(), "Ballista");
            yield return null;
            var tower = towerBase.Tower;

            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(gm.Towers.Cost("Ballista"), tower.TotalSpent, "the build cost should be recorded");

            int cost = TowerActions.UpgradeCost(tower);
            Assert.AreEqual(def.UpgradeCostTo(2), cost);
            Assert.Greater(cost, 0);

            int gold = gm.Gold;
            int spent = tower.TotalSpent;
            Assert.IsTrue(TowerActions.TryUpgrade(tower));

            Assert.AreEqual(2, tower.Level);
            Assert.AreEqual(gold - cost, gm.Gold, "upgrading should cost its price");
            Assert.AreEqual(spent + cost, tower.TotalSpent);
            Assert.AreEqual(def.AtLevel(2).power, tower.AttackPower, 0.001f);
            Assert.AreEqual(def.AtLevel(2).attackSpeed, tower.AttackSpeed, 0.001f);
            Assert.AreEqual(def.AtLevel(2).range, tower.WorldRange, 0.01f,
                "an upgraded tower is drawn bigger, but must reach exactly its catalog range");

            // Maxed out: nothing more to buy, and nothing is spent trying.
            while (TowerActions.CanUpgrade(tower))
                Assert.IsTrue(TowerActions.TryUpgrade(tower));

            Assert.AreEqual(def.MaxLevel, tower.Level);
            Assert.AreEqual(0, TowerActions.UpgradeCost(tower));
            gold = gm.Gold;
            Assert.IsFalse(TowerActions.TryUpgrade(tower));
            Assert.AreEqual(gold, gm.Gold);
            Assert.AreEqual(def.MaxLevel, tower.Level);
        }

        /// <summary>
        /// A fully upgraded Ballista reloads faster than its firing animation. It used to come off
        /// cooldown with nothing loaded and throw on every shot, which the bot runs caught.
        /// </summary>
        [UnityTest]
        public IEnumerator AMaxedTowerKeepsShootingWithoutThrowing()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var gm = GameManager.Instance;
            var towerBase = PlaceOn(FreeBase(), "Ballista");
            yield return null;
            var tower = towerBase.Tower;

            while (TowerActions.CanUpgrade(tower))
                Assert.IsTrue(TowerActions.TryUpgrade(tower));
            Assert.Greater(tower.Level, 1);

            // Park a tough unit in range and let the tower shoot it for a while.
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            spawner.SpawnUnit("HumanoidGold");
            var target = gm.ActiveUnits.Last();
            var pathing = target.GetComponent<Pathing>();
            if (pathing != null)
                pathing.enabled = false;
            target.transform.position = tower.transform.position + Vector3.right * (tower.Range * 0.3f);

            float before = target.Health;
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 4f)
                yield return null;

            Assert.Less(target.Health, before, "the maxed tower never hit anything");
        }

        [UnityTest]
        public IEnumerator UpgradingNeedsTheGoldForIt()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var gm = GameManager.Instance;
            var tower = PlaceOn(FreeBase(), "Ballista").Tower;
            yield return null;

            Assert.IsTrue(gm.TrySpend(gm.Gold)); // broke
            Assert.AreEqual(0, gm.Gold);

            Assert.IsFalse(TowerActions.TryUpgrade(tower), "upgraded without gold");
            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(0, gm.Gold);
        }

        [UnityTest]
        public IEnumerator SellingRefundsAShareAndFreesTheBase()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var gm = GameManager.Instance;
            var towerBase = PlaceOn(FreeBase(), "Mystic");
            yield return null;
            var tower = towerBase.Tower;
            var root = towerBase.TowerRoot;

            Assert.IsTrue(TowerActions.TryUpgrade(tower), "needed for a two-part refund");
            int spent = tower.TotalSpent;
            int expected = gm.Towers.SellValue(spent);
            Assert.Greater(expected, 0);
            Assert.Less(expected, spent, "selling should not pay back everything");

            int gold = gm.Gold;
            Assert.IsTrue(TowerActions.Sell(towerBase));
            Assert.AreEqual(gold + expected, gm.Gold);
            Assert.IsFalse(towerBase.HasTower, "the base should be free again");
            Assert.IsNull(towerBase.Tower);

            yield return null; // the tower is destroyed at the end of the frame
            Assert.IsTrue(root == null, "the tower should be gone from the map");

            // The freed base takes a new tower.
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            gm.AddGold(1000);
            Assert.IsTrue(placer.TryPlaceTower("Ballista", towerBase));
            Assert.AreEqual("Ballista", towerBase.Tower.name);

            // Selling nothing does nothing.
            gold = gm.Gold;
            Assert.IsFalse(TowerActions.Sell(FreeBase()));
            Assert.AreEqual(gold, gm.Gold);
        }

        [UnityTest]
        public IEnumerator RadialMenuOnATowerOffersUpgradeThenSell()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;
            yield return null; // RadialMenu.Start builds both rings

            var gm = GameManager.Instance;
            var menu = Object.FindFirstObjectByType<RadialMenu>();
            Assert.IsNotNull(menu);

            // A base near the middle of the screen, so the screenshots show the ring.
            var cam = Camera.main;
            var towerBase = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None)
                .Where(b => !b.HasTower)
                .OrderBy(b => Vector2.Distance(cam.WorldToViewportPoint(b.Position), new Vector2(0.5f, 0.45f)))
                .First();

            PlaceOn(towerBase, "Ballista");
            yield return null;
            var tower = towerBase.Tower;

            menu.OpenFor(towerBase);
            yield return null;
            Assert.IsTrue(menu.IsOpen);
            Assert.IsTrue(menu.IsManaging, "a base with a tower should offer Upgrade and Sell");
            Assert.IsTrue(menu.UpgradeButton.gameObject.activeSelf);
            Assert.IsTrue(menu.UpgradeButton.interactable, "should be affordable after PlaceOn's gold");

            var upgradeText = menu.UpgradeButton.GetComponentInChildren<UnityEngine.UI.Text>().text;
            var sellText = menu.SellButton.GetComponentInChildren<UnityEngine.UI.Text>().text;
            Assert.That(upgradeText, Does.Contain("Lv 2").And.Contain(TowerActions.UpgradeCost(tower) + "g"));
            Assert.That(sellText, Does.Contain(TowerActions.SellValue(tower) + "g"));

            // The range ring is showing, at the tower's reach.
            var ring = Object.FindFirstObjectByType<RangeRing>();
            Assert.IsNotNull(ring, "no range ring was created");
            Assert.IsTrue(ring.IsShowing, "the range ring should show while a tower is selected");
            Assert.AreEqual(tower.WorldRange, ring.Radius, 0.01f);
            TestScreenshots.Capture("radial-manage.png");

            // The Upgrade button buys a level.
            menu.UpgradeButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, tower.Level);
            Assert.IsTrue(menu.IsOpen, "the menu stays open after upgrading");

            // At the last level there is nothing to upgrade.
            while (TowerActions.CanUpgrade(tower))
                TowerActions.TryUpgrade(tower);
            menu.OpenFor(towerBase);
            yield return null;
            Assert.IsFalse(menu.UpgradeButton.gameObject.activeSelf, "a maxed tower should not offer an upgrade");
            TestScreenshots.Capture("radial-manage-max.png");

            // The Sell button sells it and closes the menu.
            int gold = gm.Gold;
            int refund = TowerActions.SellValue(tower);
            menu.SellButton.onClick.Invoke();
            Assert.AreEqual(gold + refund, gm.Gold);
            Assert.IsFalse(towerBase.HasTower);
            Assert.IsFalse(menu.IsOpen, "the menu should close after selling");
            Assert.IsFalse(ring.IsShowing, "the range ring should go with it");

            // The same base now offers the build options again.
            menu.OpenFor(towerBase);
            yield return null;
            Assert.IsFalse(menu.IsManaging);
            Assert.That(menu.Options.Select(o => o.name), Is.EquivalentTo(new[] { "Btn_Ballista", "Btn_Fire", "Btn_Mystic" }));
            TestScreenshots.Capture("radial-build.png");
        }
    }
}
