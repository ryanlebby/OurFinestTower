using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Builds scenes that hold no hand-placed art, so they never need editor work.
/// Run in batch mode with -executeMethod SceneBuilder.BuildMainMenu.
/// </summary>
public static class SceneBuilder
{
    const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Tools/Our Finest Tower/Build the main menu scene")]
    public static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraObject = new GameObject("Main Camera", typeof(Camera));
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.09f, 0.13f);
        camera.orthographic = true;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        new GameObject("MainMenu", typeof(MainMenu));

        Directory.CreateDirectory(Path.GetDirectoryName(MainMenuPath));
        EditorSceneManager.SaveScene(scene, MainMenuPath);
        AddToBuildSettingsFirst(MainMenuPath);

        Debug.Log("[SceneBuilder] wrote " + MainMenuPath + "; build scenes: " +
                  string.Join(", ", EditorBuildSettings.scenes.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray()));

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>Puts the scene first in the build list (the game opens on it), keeping the rest.</summary>
    static void AddToBuildSettingsFirst(string path)
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(path, true)
        };

        foreach (var scene in EditorBuildSettings.scenes)
            if (scene.path != path)
                scenes.Add(scene);

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
