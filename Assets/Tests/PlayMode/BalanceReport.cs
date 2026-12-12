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
    /// Not a pass/fail test: a bot plays a level fast-forwarded, several seeded runs in a row,
    /// and writes Logs/SmokeTest/balance.txt (HP, gold and towers per wave, then a summary).
    /// Run it with tools/balance-report.sh. Three environment variables steer it:
    ///   BALANCE_LEVEL  scene name, default hexGRidTest
    ///   BALANCE_BOT    build-only | upgrader | mixed, default upgrader
    ///   BALANCE_SEEDS  comma separated, default 1,2,3
    /// Seeding makes runs repeatable enough to compare settings; frame timing still varies a
    /// little, so judge a change by the three runs together, never by one.
    /// </summary>
    public class BalanceReport
    {
        const float Speed = 2f;              // time scale; higher is faster but less faithful
        const float MaxRealSeconds = 420f;   // per run
        const int BuildBeforeUpgrading = 6;  // towers on the map before the bot starts upgrading

        /// <summary>What one run of the bot produced.</summary>
        class RunResult
        {
            public int Seed;
            public bool Won;
            public int Health;
            public int MaxHealth;
            public int Gold;
            public int Wave;
            public int Towers;
            public int Upgrades;
            public float Seconds;
        }

        static string Env(string name, string fallback)
        {
            var value = System.Environment.GetEnvironmentVariable(name);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        static string[] BuildOrderFor(string bot)
        {
            return bot == "mixed"
                ? new[] { "Ballista", "Ballista", "Mystic", "Fire", "Ballista", "Mystic" }
                : new[] { "Ballista", "Ballista", "Mystic" };
        }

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
        [Timeout(1800000)]
        public IEnumerator GreedyBotPlaysFullLevel()
        {
            string level = Env("BALANCE_LEVEL", "hexGRidTest");
            string bot = Env("BALANCE_BOT", "upgrader");
            var seeds = Env("BALANCE_SEEDS", "1,2,3").Split(',')
                .Select(s => int.Parse(s.Trim())).ToArray();

            var report = new StringBuilder();
            report.AppendLine($"Balance report: {level}, bot '{bot}', build order {string.Join(" > ", BuildOrderFor(bot))}, speed x{Speed}");
            report.AppendLine($"Seeds: {string.Join(", ", seeds.Select(s => s.ToString()).ToArray())}");
            report.AppendLine();

            var results = new List<RunResult>();
            foreach (int seed in seeds)
            {
                var result = new RunResult { Seed = seed };
                yield return PlayOnce(level, bot, seed, report, result);
                results.Add(result);
                report.AppendLine();
            }

            report.AppendLine("== Summary");
            foreach (var r in results)
                report.AppendLine($"  seed {r.Seed,-4} {(r.Won ? "win " : "LOSS")}  HP {r.Health}/{r.MaxHealth}  wave {r.Wave}  gold {r.Gold}  {r.Towers} towers, {r.Upgrades} upgrades, {r.Seconds:0}s");

            int wins = results.Count(r => r.Won);
            var health = results.Select(r => r.Health).ToList();
            report.AppendLine($"  wins {wins}/{results.Count}; HP left min {health.Min()}, mean {health.Average():0.0}, max {health.Max()}");

            var outPath = Path.Combine(TestScreenshots.OutputDir(), "balance.txt");
            File.WriteAllText(outPath, report.ToString());
            Debug.Log(report.ToString());
        }

        IEnumerator PlayOnce(string level, string bot, int seed, StringBuilder report, RunResult result)
        {
            UnityEngine.Random.InitState(seed);
            yield return SceneManager.LoadSceneAsync(level);
            yield return null;

            var gm = GameManager.Instance;
            var placer = Object.FindFirstObjectByType<PlaceTower>();
            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            var castle = Object.FindFirstObjectByType<PlayerBase>();
            var bases = Object.FindObjectsByType<TowerBase>(FindObjectsSortMode.None).ToList();
            var pathPoints = SamplePath(spawner.Path, 1f);
            Assert.IsTrue(spawner.WaveMode, level + " has no waves");

            var buildOrder = BuildOrderFor(bot);
            bool upgrades = bot != "build-only";
            int built = 0, upgraded = 0;
            float simStart = Time.time;
            var towersBuilt = new List<string>();
            int hpAtWaveStart = castle.CurrentHealth;

            report.AppendLine($"-- seed {seed}: gold {gm.Gold}, HP {castle.CurrentHealth}/{castle.maxHealth}, {bases.Count} bases, {spawner.TotalWaves} waves");

            spawner.WaveStarted += w =>
            {
                hpAtWaveStart = castle.CurrentHealth;
                report.AppendLine($"[{Time.time - simStart,6:0}s] Wave {w} starts: HP {castle.CurrentHealth}, gold {gm.Gold}, {built} towers ({upgraded} upgrades), {spawner.Waves.waves[w - 1].UnitCount} units");
            };
            spawner.WaveCleared += w =>
                report.AppendLine($"[{Time.time - simStart,6:0}s] Wave {w} cleared: HP {castle.CurrentHealth} (lost {hpAtWaveStart - castle.CurrentHealth}), gold {gm.Gold}");

            Time.timeScale = Speed;
            float realStart = Time.realtimeSinceStartup;

            while (gm.IsPlaying && Time.realtimeSinceStartup - realStart < MaxRealSeconds)
            {
                // Spread a few towers first, then buy whichever improvement is cheaper: another
                // tower, or a level on the one covering the most path. A player does much the same.
                string nextTower = buildOrder[built % buildOrder.Length];
                bool boardFull = bases.All(b => b.HasTower);

                if (upgrades && built >= BuildBeforeUpgrading)
                {
                    var pick = bases
                        .Where(b => b.HasTower && TowerActions.CanUpgrade(b.Tower))
                        .Where(b => gm.CanAfford(TowerActions.UpgradeCost(b.Tower)))
                        .Where(b => boardFull || TowerActions.UpgradeCost(b.Tower) <= PlaceTower.TowerCost(nextTower))
                        .OrderByDescending(b => Coverage(pathPoints, b, b.Tower.Range))
                        .FirstOrDefault();

                    if (pick != null)
                    {
                        int cost = TowerActions.UpgradeCost(pick.Tower);
                        string what = pick.Tower.name;
                        if (TowerActions.TryUpgrade(pick.Tower))
                        {
                            upgraded++;
                            report.AppendLine($"[{Time.time - simStart,6:0}s]   upgraded {what} to level {pick.Tower.Level} for {cost}g, gold left {gm.Gold}");
                            yield return null;
                            continue;
                        }
                    }
                }

                string next = nextTower;
                if (gm.CanAfford(PlaceTower.TowerCost(next)))
                {
                    float range = RangeOf(next);
                    var best = bases.Where(b => !b.HasTower)
                        .OrderByDescending(b => Coverage(pathPoints, b, range))
                        .FirstOrDefault();

                    if (best != null && placer.TryPlaceTower(next, best))
                    {
                        built++;
                        towersBuilt.Add(next);
                        report.AppendLine($"[{Time.time - simStart,6:0}s]   built {next} #{built} (covers {Coverage(pathPoints, best, range)} path points), gold left {gm.Gold}");
                    }
                }

                yield return null;
            }

            result.Won = gm.State == GameManager.GameState.Victory;
            result.Health = castle.CurrentHealth;
            result.MaxHealth = castle.maxHealth;
            result.Gold = gm.Gold;
            result.Wave = spawner.CurrentWave;
            result.Towers = built;
            result.Upgrades = upgraded;
            result.Seconds = Time.time - simStart;

            report.AppendLine($"   result: {gm.State} after {result.Seconds:0}s; wave {result.Wave}/{spawner.TotalWaves}; HP {result.Health}/{result.MaxHealth}; gold {result.Gold}");
            report.AppendLine($"   towers: {built} ({string.Join(", ", towersBuilt.GroupBy(t => t).Select(g => g.Count() + " " + g.Key).ToArray())}), {upgraded} upgrades; free bases left {bases.Count(b => !b.HasTower)}");

            Time.timeScale = 1f;
            TestScreenshots.Capture("balance_end_seed" + seed + ".png");
        }

        static int Coverage(List<Vector3> pathPoints, TowerBase towerBase, float range)
        {
            return pathPoints.Count(p => Flat(p, towerBase.Position) <= range);
        }

        static float RangeOf(string towerName)
        {
            var catalog = GameManager.Instance.Towers;
            var def = catalog == null ? null : catalog.Get(towerName);
            if (def != null && def.AtLevel(1) != null)
                return def.AtLevel(1).range;

            var prefab = PlaceTower.TowerPrefab(towerName);
            var tower = prefab == null ? null : prefab.GetComponentInChildren<Tower>();
            return tower == null ? 0f : tower.Range;
        }
    }
}
