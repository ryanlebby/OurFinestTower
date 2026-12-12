using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// Builds one of each tower where the road passes them, lets a wave walk in, and saves a burst
    /// of frames while they shoot. Not a check of anything on its own - it is how the towers get
    /// looked at in motion, since the renderers in TileSheetRenderer can only hold a still pose.
    ///
    /// It does assert that the towers actually fired, because frames of three towers standing idle
    /// would look like frames of three broken towers.
    /// </summary>
    public class TowerActionShots
    {
        const string SceneName = "Level_01";

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TheTowersShootAndAreCaughtDoingIt()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var placer = Object.FindFirstObjectByType<PlaceTower>();
            GameManager.Instance.AddGold(5000);

            // The bases nearest the road, so the shots are in frame rather than off at the edges.
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            var bases = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None)
                .Where(b => !b.HasTower)
                .OrderBy(b => Vector3.Distance(b.Position, spawner.transform.position))
                .ToList();

            string[] wanted = { "Ballista", "Mystic", "Fire" };
            for (int i = 0; i < wanted.Length && i < bases.Count; i++)
                Assert.IsTrue(placer.TryPlaceTower(wanted[i], bases[i]),
                    "could not build a " + wanted[i]);

            var towers = Object.FindObjectsByType<Tower>(FindObjectsSortMode.None).ToList();
            Assert.AreEqual(wanted.Length, towers.Count, "the three towers are not all standing");

            // The level camera sees the whole map, which leaves the three towers as thumbnails in a
            // corner. Keep its angle - that is the angle the game is played from - and bring it in
            // on them, so a frame of this burst is worth looking at.
            var camera = Camera.main;
            if (camera != null)
            {
                var middle = towers.Aggregate(Vector3.zero, (sum, t) => sum + t.transform.position)
                             / towers.Count;
                camera.transform.position = middle - camera.transform.forward * 13f;
            }

            // Let a wave arrive, then take the burst while they are busy.
            float waited = 0f;
            while (waited < 60f && GameManager.Instance.ActiveUnits.Count(u => u != null && u.IsAlive) < 2)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.Less(waited, 60f, "no units ever reached the towers");

            bool anybodyFired = false;
            for (int frame = 0; frame < 10; frame++)
            {
                TestScreenshots.Capture("tower-action-" + frame.ToString("00") + ".png");

                // A loaded projectile that has left its tower, or flames alight, is a tower working.
                anybodyFired |= towers.OfType<FireTower>().Any(f => f.IsBurning);
                anybodyFired |= Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None)
                                      .Any(p => p.IsFired);

                float until = Time.time + 0.35f;
                while (Time.time < until)
                    yield return null;
            }

            Assert.IsTrue(anybodyFired, "ten frames and not one tower was shooting or burning");
        }
    }
}
