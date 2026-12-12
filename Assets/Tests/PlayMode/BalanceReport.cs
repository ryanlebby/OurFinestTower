using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// Not a pass/fail test: a bot plays the whole level fast-forwarded and writes
    /// Logs/SmokeTest/balance.txt (HP, gold and towers per wave, and the result).
    /// The bot spends gold as soon as it can (Ballista, Ballista, Mystic, ...) on the
    /// free tower base that covers the most of the path. Run it with tools/balance-report.sh.
    /// </summary>
    public class BalanceReport
    {
        const string SceneName = "hexGRidTest";
        const float Speed = 2f;              // time scale; higher is faster but less faithful
        const float MaxRealSeconds = 600f;
        static readonly string[] BuildOrder = { "Ballista", "Ballista", "Mystic" };

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        static List<Vector3> SamplePath(UnitPath path, float step)
        {
            var points = new List<Vector3>();
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector3 a = path.At(i).position, b = path.At(i + 1).position;
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / step));
                for (int k = 0; k < n; k++)
                    points.Add(Vector3.Lerp(a, b, k / (float)n));
            }
            return points;
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = 0; b.y = 0;
            return Vector3.Distance(a, b);
        }

        [UnityTest]
        [Explicit, Category("Balance")]
        [Timeout(900000)]
        public IEnumerator GreedyBotPlaysFullLevel()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var gm = GameManager.Instance;
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            var castle = Object.FindFirstObjectByType<PlayerBase>();
            var bases = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None).ToList();
            var pathPoints = SamplePath(spawner.Path, 1f);
            Assert.IsTrue(spawner.WaveMode, "level has no waves");

            var report = new StringBuilder();
            report.AppendLine($"Balance report: {SceneName}, greedy bot, build order {string.Join(" > ", BuildOrder)}, speed x{Speed}");
            report.AppendLine($"Start: gold {gm.Gold}, HP {castle.CurrentHealth}/{castle.maxHealth}, {bases.Count} tower bases, {spawner.TotalWaves} waves");
            int built = 0;
            float simStart = Time.time;
            var towersBuilt = new List<string>();
            int hpAtWaveStart = castle.CurrentHealth;

            spawner.WaveStarted += w =>
            {
                hpAtWaveStart = castle.CurrentHealth;
                report.AppendLine($"[{Time.time - simStart,6:0}s] Wave {w} starts: HP {castle.CurrentHealth}, gold {gm.Gold}, towers {built} ({spawner.Waves.waves[w - 1].UnitCount} units)");
            };
            spawner.WaveCleared += w =>
                report.AppendLine($"[{Time.time - simStart,6:0}s] Wave {w} cleared: HP {castle.CurrentHealth} (lost {hpAtWaveStart - castle.CurrentHealth}), gold {gm.Gold}");

            Time.timeScale = Speed;
            float realStart = Time.realtimeSinceStartup;
            while (gm.IsPlaying && Time.realtimeSinceStartup - realStart < MaxRealSeconds)
            {
                string next = BuildOrder[built % BuildOrder.Length];
                if (gm.CanAfford(PlaceTower.TowerCost(next)))
                {
                    float range = PlaceTower.TowerPrefab(next).GetComponentInChildren<Tower>().Range;
                    var best = bases.Where(b => !b.HasTower)
                        .OrderByDescending(b => pathPoints.Count(p => Flat(p, b.Position) <= range))
                        .FirstOrDefault();
                    if (best != null && placer.TryPlaceTower(next, best))
                    {
                        built++;
                        towersBuilt.Add(next);
                        report.AppendLine($"[{Time.time - simStart,6:0}s]   built {next} #{built} (covers {pathPoints.Count(p => Flat(p, best.Position) <= range)} path points), gold left {gm.Gold}");
                    }
                }
                yield return null;
            }

            report.AppendLine();
            report.AppendLine($"Result: {gm.State} after {Time.time - simStart:0}s game time; wave {spawner.CurrentWave}/{spawner.TotalWaves}; HP {castle.CurrentHealth}/{castle.maxHealth}; gold {gm.Gold}");
            report.AppendLine($"Towers: {built} ({string.Join(", ", towersBuilt.GroupBy(t => t).Select(g => g.Count() + " " + g.Key).ToArray())}); free bases left {bases.Count(b => !b.HasTower)}");

            Time.timeScale = 1f;
            TestScreenshots.Capture("balance_end.png");
            var path = Path.Combine(TestScreenshots.OutputDir(), "balance.txt");
            File.WriteAllText(path, report.ToString());
            Debug.Log(report.ToString());
        }
    }
}
