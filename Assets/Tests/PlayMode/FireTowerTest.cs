using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>The Fire tower burns everything in range at once, and the Sphere unit works (M-015).</summary>
    public class FireTowerTest
    {
        const string SceneName = "hexGRidTest";

        FireTower PlaceFireTower()
        {
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            var towerBase = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None).First(b => !b.HasTower);
            GameManager.Instance.AddGold(1000);
            Assert.IsTrue(placer.TryPlaceTower("Fire", towerBase), "could not build a Fire tower");
            return (FireTower)towerBase.Tower;
        }

        Unit SpawnAt(string unitName, Vector3 position)
        {
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            spawner.SpawnUnit(unitName);
            var unit = GameManager.Instance.ActiveUnits.Last();
            var pathing = unit.GetComponent<Pathing>();
            if (pathing != null)
                pathing.enabled = false;
            unit.transform.position = position;
            return unit;
        }

        [UnityTest]
        public IEnumerator FireTowerBurnsEveryUnitInRangeAndNothingOutside()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var tower = PlaceFireTower();
            yield return null;

            var def = GameManager.Instance.Towers.Get("Fire");
            Assert.IsNotNull(def, "Fire is not in towers.json");
            Assert.AreEqual(def.AtLevel(1).range, tower.Range, 0.001f);
            Assert.IsFalse(tower.IsBurning, "the flames should be out with nothing in range");

            var at = tower.transform.position;
            var near = SpawnAt("HumanoidYellow", at + Vector3.right * (tower.Range * 0.4f));
            var alsoNear = SpawnAt("HumanoidYellow", at + Vector3.left * (tower.Range * 0.6f));
            var far = SpawnAt("HumanoidYellow", at + Vector3.right * (tower.Range * 8f));

            float nearBefore = near.Health, alsoBefore = alsoNear.Health, farBefore = far.Health;

            tower.RefreshUnitsInRange();
            Assert.AreEqual(2, tower.UnitsInRange.Count, "only the two close units are in range");
            tower.Burn();

            Assert.AreEqual(nearBefore - tower.AttackPower, near.Health, 0.001f);
            Assert.AreEqual(alsoBefore - tower.AttackPower, alsoNear.Health, 0.001f,
                "every unit in range should be burned, not just one");
            Assert.AreEqual(farBefore, far.Health, 0.001f, "a unit out of range should be untouched");

            // It lights up while something is in reach, and goes out again.
            yield return null;
            Assert.IsTrue(tower.IsBurning);

            // One of each tower, for a look at the three of them together.
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            var cam = Camera.main;
            foreach (var other in new[] { "Ballista", "Mystic" })
            {
                var spot = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None)
                    .Where(b => !b.HasTower)
                    .OrderBy(b => Vector2.Distance(cam.WorldToViewportPoint(b.Position), new Vector2(0.5f, 0.45f)))
                    .First();
                Assert.IsTrue(placer.TryPlaceTower(other, spot));
            }
            yield return null;
            TestScreenshots.Capture("towers.png");
            near.Deactivate();
            alsoNear.Deactivate();
            yield return null;
            Assert.IsFalse(tower.IsBurning, "the flames should go out when the last unit leaves");
        }

        [UnityTest]
        public IEnumerator FireTowerSurvivesKillingWhatItIsBurningAndAnEmptyField()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var tower = PlaceFireTower();
            yield return null;

            // Nothing in range: no errors, no flames.
            tower.RefreshUnitsInRange();
            tower.Burn();
            yield return null;
            Assert.IsFalse(tower.IsBurning);

            // A crowd it can kill outright: the list changes under it as each one dies.
            var at = tower.transform.position;
            var crowd = Enumerable.Range(0, 4)
                .Select(i => SpawnAt("HumanoidYellow", at + Vector3.right * (tower.Range * 0.3f) + Vector3.forward * i * 0.2f))
                .ToList();
            foreach (var unit in crowd)
                unit.Health = 1f; // one burn kills

            int gold = GameManager.Instance.Gold;
            tower.RefreshUnitsInRange();
            tower.Burn();

            Assert.IsTrue(crowd.All(u => !u.IsAlive), "all four should have died");
            Assert.Greater(GameManager.Instance.Gold, gold, "kills should still pay");
            yield return null; // another frame with the dead units gone: must not throw
        }

        [UnityTest]
        public IEnumerator SphereUnitSpawnsWalksAndCanBeShot()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            Assert.That(spawner.UnitNames, Does.Contain("Sphere"), "the spawner cannot make a Sphere");

            spawner.SpawnUnit("Sphere");
            var sphere = GameManager.Instance.ActiveUnits.Last();
            Assert.AreEqual("Sphere", sphere.Name);
            Assert.IsNotNull(sphere.ProjectileContactPoint, "arrows need something to aim at");
            Assert.Greater(GameManager.Instance.Economy.KillReward("Sphere"), 0, "a Sphere pays nothing");

            var start = sphere.transform.position;
            yield return new WaitForSeconds(0.5f);
            Assert.AreNotEqual(start, sphere.transform.position, "the Sphere did not move");

            // It can be shot at without the projectile code tripping over it.
            var tower = PlaceFireTower();
            yield return null;
            sphere.GetComponent<Pathing>().enabled = false;
            sphere.transform.position = tower.transform.position + Vector3.right * (tower.Range * 0.3f);

            float before = sphere.Health;
            tower.RefreshUnitsInRange();
            tower.Burn();
            Assert.Less(sphere.Health, before);
        }
    }
}
