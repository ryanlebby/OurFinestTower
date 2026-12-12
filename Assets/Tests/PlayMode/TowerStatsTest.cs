using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// Towers take their stats from Resources/Balance/towers.json, pick the nearest target in
    /// range, and hand their current damage to every projectile they load (M-008, M-009).
    /// </summary>
    public class TowerStatsTest
    {
        const string SceneName = "hexGRidTest";

        Tower PlaceOne(string towerName)
        {
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            var towerBase = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None).First(b => !b.HasTower);
            Assert.IsTrue(placer.TryPlaceTower(towerName, towerBase), "could not place a " + towerName);
            return Object.FindObjectsByType<Tower>(FindObjectsSortMode.None)
                .First(t => t.name == towerName && Vector3.Distance(t.transform.position, towerBase.Position) < 2f);
        }

        /// <summary>A unit parked where we put it: its pathing is switched off.</summary>
        Unit SpawnStill(Vector3 position)
        {
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            spawner.SpawnUnit("HumanoidYellow");
            var unit = GameManager.Instance.ActiveUnits.Last();
            var pathing = unit.GetComponent<Pathing>();
            if (pathing != null)
                pathing.enabled = false;
            unit.transform.position = position;
            return unit;
        }

        [UnityTest]
        public IEnumerator TowerStatsComeFromTheCatalogAndUpgradeWithTheLevel()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var catalog = GameManager.Instance.Towers;
            var def = catalog.Get("Ballista");
            Assert.IsNotNull(def, "Ballista is not in towers.json");

            var tower = PlaceOne("Ballista");
            yield return null; // Tower.Start applies level 1

            Assert.AreEqual(1, tower.Level);
            Assert.AreEqual(def.MaxLevel, tower.MaxLevel);
            Assert.AreEqual(def.AtLevel(1).power, tower.AttackPower, 0.001f);
            Assert.AreEqual(def.AtLevel(1).attackSpeed, tower.AttackSpeed, 0.001f);
            Assert.AreEqual(def.AtLevel(1).range, tower.Range, 0.001f);
            Assert.AreEqual(tower.Range, tower.GetComponent<SphereCollider>().radius, 0.001f,
                "the range collider must match the range");

            // Upgrading swaps in the next level's numbers, collider included.
            Assert.IsTrue(tower.ApplyLevel(2));
            Assert.AreEqual(2, tower.Level);
            Assert.AreEqual(def.AtLevel(2).power, tower.AttackPower, 0.001f);
            Assert.AreEqual(def.AtLevel(2).range, tower.GetComponent<SphereCollider>().radius, 0.001f);

            // A level the catalog does not have changes nothing.
            float power = tower.AttackPower;
            Assert.IsFalse(tower.ApplyLevel(def.MaxLevel + 1));
            Assert.AreEqual(2, tower.Level);
            Assert.AreEqual(power, tower.AttackPower, 0.001f);
        }

        [UnityTest]
        public IEnumerator TowerTargetsTheNearestUnitInRangeAndDropsItWhenItLeavesOrDies()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var tower = PlaceOne("Ballista");
            yield return null;
            var at = tower.transform.position;

            var far = SpawnStill(at + Vector3.right * (tower.Range * 10f));
            var near = SpawnStill(at + Vector3.right * (tower.Range * 0.5f));
            var nearer = SpawnStill(at + Vector3.right * (tower.Range * 0.2f));

            tower.AcquireTarget();
            Assert.AreSame(nearer, tower.TargetedEnemy, "should target the closest unit in range");

            // Out of range: dropped.
            nearer.transform.position = at + Vector3.right * (tower.Range * 5f);
            tower.ValidateTarget();
            Assert.IsNull(tower.TargetedEnemy);

            tower.AcquireTarget();
            Assert.AreSame(near, tower.TargetedEnemy, "should fall back to the next unit in range");

            // Dead: dropped, and a unit out of range is never picked up.
            near.TakeDamage(near.MaxHealth * 10f);
            tower.ValidateTarget();
            Assert.IsNull(tower.TargetedEnemy);

            tower.AcquireTarget();
            Assert.IsNull(tower.TargetedEnemy, "only the far unit is left and it is out of range");
            Assert.IsTrue(far.IsAlive);
        }

        [UnityTest]
        public IEnumerator PooledProjectilesUseTheTowersCurrentDamage()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var tower = PlaceOne("Ballista");
            yield return null;

            tower.LoadProjectile();
            var projectile = tower.LoadedProjectile;
            Assert.IsNotNull(projectile);
            Assert.AreEqual(tower.AttackPower, projectile.AttackPower, 0.001f);
            Assert.AreEqual(tower.Range, projectile.Range, 0.001f);

            // Send it back to the pool, upgrade the tower, and load again: same object, new damage.
            projectile.gameObject.SetActive(false);
            tower.LoadedProjectile = null;
            Assert.IsTrue(tower.ApplyLevel(2));
            float upgraded = tower.AttackPower;

            tower.LoadProjectile();
            Assert.AreSame(projectile, tower.LoadedProjectile, "the pooled projectile should be reused");
            Assert.AreEqual(upgraded, tower.LoadedProjectile.AttackPower, 0.001f,
                "a reused projectile must carry the tower's upgraded damage");
        }
    }
}
