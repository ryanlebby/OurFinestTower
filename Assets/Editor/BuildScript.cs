using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Command-line builds. Run with:
///   Unity.exe -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows [-buildOutput Build/Windows]
/// Builds every enabled scene in Build Settings. Exits with code 1 if the build fails.
/// </summary>
public static class BuildScript
{
    const string DefaultOutputDir = "Build/Windows";

    public static void BuildWindows()
    {
        var outDir = GetArg("-buildOutput") ?? DefaultOutputDir;
        var exePath = Path.Combine(outDir, PlayerSettings.productName.Replace(" ", "") + ".exe");

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
            Fail("No enabled scenes in Build Settings.");

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };

        Debug.Log($"[BuildScript] Building {string.Join(", ", scenes)} -> {exePath}");
        var report = BuildPipeline.BuildPlayer(options);
        var s = report.summary;
        Debug.Log($"[BuildScript] Result: {s.result}, errors: {s.totalErrors}, warnings: {s.totalWarnings}, " +
                  $"size: {s.totalSize / (1024 * 1024)} MB, time: {s.totalTime.TotalSeconds:0}s");

        if (s.result != BuildResult.Succeeded)
            Fail($"Build {s.result}.");
    }

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    static void Fail(string message)
    {
        Debug.LogError("[BuildScript] " + message);
        if (Application.isBatchMode)
            EditorApplication.Exit(1);
        throw new Exception(message);
    }
}
