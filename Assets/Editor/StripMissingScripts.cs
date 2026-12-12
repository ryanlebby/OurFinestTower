using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Removes components whose script no longer exists from a scene. Two tiles in Level_01 carry
/// one each, left behind by the 2018 cleanup, and the player logs a warning for them on load.
/// Run with -executeMethod StripMissingScripts.CleanScenes.
/// </summary>
public static class StripMissingScripts
{
    static readonly string[] Scenes =
    {
        "Assets/Scenes/Level_01.unity",
        "Assets/Scenes/Level_02.unity",
        "Assets/Scenes/MainMenu.unity",
    };

    public static void CleanScenes()
    {
        int total = 0;

        foreach (var path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int removed = 0;

            foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                if (count == 0)
                    continue;

                Debug.Log("[StripMissingScripts] " + transform.name + ": " + count + " missing script(s)");
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
            }

            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[StripMissingScripts] " + path + ": removed " + removed);
            total += removed;
        }

        Debug.Log("[StripMissingScripts] removed " + total + " in all");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }
}
