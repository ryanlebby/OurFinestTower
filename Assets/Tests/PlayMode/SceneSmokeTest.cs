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
    /// Loads the scene, lets it run, collects every error/exception and saves
    /// screenshots (HUD included) so the result can be reviewed without the editor.
    /// Output goes to Logs/SmokeTest/ (summary.txt, shot_*.png).
    /// </summary>
    public class SceneSmokeTest
    {
        const string SceneName = "hexGRidTest";
        static readonly float[] ShotTimes = { 2f, 10f, 20f, 30f };

        readonly List<string> problems = new List<string>();
        readonly Dictionary<string, int> warnings = new Dictionary<string, int>();

        void OnLog(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                warnings.TryGetValue(message, out var n);
                warnings[message] = n + 1;
            }
            else if (type != LogType.Log)
            {
                problems.Add($"[{type}] {message}\n{stackTrace}".TrimEnd());
            }
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Scene_Runs_Without_Errors()
        {
            // Errors are collected and reported in one place instead of failing on the first one.
            LogAssert.ignoreFailingMessages = true;
            Application.targetFrameRate = 60;
            var outDir = TestScreenshots.OutputDir();
            foreach (var old in Directory.GetFiles(outDir, "shot_*.png")) File.Delete(old);

            Application.logMessageReceived += OnLog;
            float start;
            try
            {
                yield return SceneManager.LoadSceneAsync(SceneName);
                start = Time.realtimeSinceStartup;
                foreach (var t in ShotTimes)
                {
                    while (Time.realtimeSinceStartup - start < t) yield return null;
                    TestScreenshots.Capture($"shot_{t:00}s.png");
                }
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }

            var summary = new StringBuilder();
            summary.AppendLine($"Scene: {SceneName}  ran {Time.realtimeSinceStartup - start:0.0}s  frames: {Time.frameCount}");
            summary.AppendLine($"Errors/exceptions: {problems.Count}");
            foreach (var p in problems.Distinct()) summary.AppendLine(p).AppendLine();
            summary.AppendLine($"Distinct warnings: {warnings.Count}");
            foreach (var w in warnings) summary.AppendLine($"  x{w.Value}  {w.Key}");
            summary.AppendLine("Root objects:");
            foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
                summary.AppendLine($"  {go.name} ({go.transform.childCount} children){(go.activeSelf ? "" : " [inactive]")}");
            File.WriteAllText(Path.Combine(outDir, "summary.txt"), summary.ToString());

            Assert.IsEmpty(problems, $"{problems.Count} error(s) while running {SceneName}; see {outDir}/summary.txt");
        }
    }
}
