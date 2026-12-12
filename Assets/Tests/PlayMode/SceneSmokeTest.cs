using System;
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
    /// Loads a scene, lets it run, collects every error/exception and saves
    /// screenshots (HUD included) so the result can be reviewed without the editor.
    /// Output goes to Logs/SmokeTest/ (or the SMOKE_TEST_OUT environment variable).
    /// </summary>
    public class SceneSmokeTest
    {
        const string SceneName = "hexGRidTest";
        static readonly float[] ShotTimes = { 2f, 10f, 20f, 30f };
        const int ShotWidth = 1280;
        const int ShotHeight = 720;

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

        static string OutputDir()
        {
            var dir = Environment.GetEnvironmentVariable("SMOKE_TEST_OUT");
            if (string.IsNullOrEmpty(dir))
                dir = Path.Combine(Application.dataPath, "..", "Logs", "SmokeTest");
            Directory.CreateDirectory(dir);
            return Path.GetFullPath(dir);
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator Scene_Runs_Without_Errors()
        {
            // Errors are collected and reported in one place instead of failing on the first one.
            LogAssert.ignoreFailingMessages = true;
            Application.targetFrameRate = 60;
            var outDir = OutputDir();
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
                    Capture(Path.Combine(outDir, $"shot_{t:00}s.png"));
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

        /// <summary>Renders the main camera to a PNG, temporarily routing overlay canvases through it.</summary>
        static void Capture(string path)
        {
            var cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (cam == null) { Debug.LogWarning("SmokeTest: no camera to capture"); return; }

            var rt = RenderTexture.GetTemporary(ShotWidth, ShotHeight, 24);
            var changed = new List<Canvas>();
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = cam.nearClipPlane + 0.05f;
                changed.Add(c);
            }

            var prevTarget = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            cam.targetTexture = prevTarget;

            foreach (var c in changed)
            {
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.worldCamera = null;
            }

            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);

            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
        }
    }
}
