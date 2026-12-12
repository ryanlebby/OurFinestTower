using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>Saves screenshots during play-mode tests so results can be reviewed without the editor.</summary>
    public static class TestScreenshots
    {
        const int Width = 1280;
        const int Height = 720;

        /// <summary>Logs/SmokeTest/ under the project, or the SMOKE_TEST_OUT environment variable.</summary>
        public static string OutputDir()
        {
            var dir = Environment.GetEnvironmentVariable("SMOKE_TEST_OUT");
            if (string.IsNullOrEmpty(dir))
                dir = Path.Combine(Application.dataPath, "..", "Logs", "SmokeTest");
            Directory.CreateDirectory(dir);
            return Path.GetFullPath(dir);
        }

        /// <summary>Renders the main camera to OutputDir()/fileName, temporarily routing overlay canvases through it.</summary>
        public static void Capture(string fileName)
        {
            var path = Path.Combine(OutputDir(), fileName);
            var cam = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (cam == null) { Debug.LogWarning("TestScreenshots: no camera to capture"); return; }

            var rt = RenderTexture.GetTemporary(Width, Height, 24);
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
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);

            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
        }
    }
}
