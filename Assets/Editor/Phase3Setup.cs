using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-shot asset surgery for the Fire tower and the Sphere unit, so no hand work in the
/// editor is needed. Safe to run again: every step checks first. Run in batch mode with
/// -executeMethod Phase3Setup.Run (see tools/phase3-setup.sh).
/// </summary>
public static class Phase3Setup
{
    const string FirePrefab = "Assets/Prefabs 2.0/Towers/Fire Tower/PREFAB Tower_Fire.prefab";
    const string SpherePrefab = "Assets/Prefabs 2.0/Units/Geometric/Unit_Sphere.prefab";
    const string FireScript = "Assets/Scripts/Towers/FireTower.cs";
    const string Scene = "Assets/Scenes/hexGRidTest.unity";

    [MenuItem("Tools/Our Finest Tower/Set up Fire tower and Sphere unit")]
    public static void Run()
    {
        int changes = 0;
        changes += ConvertFireTower() ? 1 : 0;
        changes += FixSphereUnit() ? 1 : 0;
        changes += UpdateScene();

        AssetDatabase.SaveAssets();
        Debug.Log("[Phase3Setup] done, " + changes + " change(s)");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>Gives the Fire tower prefab the FireTower behaviour and a range trigger.</summary>
    static bool ConvertFireTower()
    {
        var script = AssetDatabase.LoadAssetAtPath<MonoScript>(FireScript);
        if (script == null)
        {
            Debug.LogError("[Phase3Setup] " + FireScript + " not found");
            return false;
        }

        var root = PrefabUtility.LoadPrefabContents(FirePrefab);
        bool changed = false;
        try
        {
            var tower = root.GetComponentInChildren<Tower>(true);
            if (tower == null)
            {
                Debug.LogError("[Phase3Setup] no Tower component on the Fire prefab");
                return false;
            }

            // Swapping the script destroys the old component, so keep hold of its object first.
            var towerObject = tower.gameObject;

            if (!(tower is FireTower))
            {
                var so = new SerializedObject(tower);
                so.FindProperty("m_Script").objectReferenceValue = script;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
                Debug.Log("[Phase3Setup] Fire tower now uses FireTower");
            }

            var collider = towerObject.GetComponent<SphereCollider>();
            if (collider == null)
            {
                collider = towerObject.AddComponent<SphereCollider>();
                changed = true;
                Debug.Log("[Phase3Setup] added the range trigger");
            }
            if (!collider.isTrigger)
            {
                collider.isTrigger = true;
                changed = true;
            }

            if (changed)
                PrefabUtility.SaveAsPrefabAsset(root, FirePrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return changed;
    }

    /// <summary>
    /// The Sphere unit has no projectile contact point, which is what arrows aim at: without
    /// one every shot at a Sphere throws. Its own transform is the target.
    /// </summary>
    static bool FixSphereUnit()
    {
        var root = PrefabUtility.LoadPrefabContents(SpherePrefab);
        bool changed = false;
        try
        {
            var unit = root.GetComponentInChildren<Unit>(true);
            if (unit == null)
            {
                Debug.LogError("[Phase3Setup] no Unit component on the Sphere prefab");
                return false;
            }

            if (unit.ProjectileContactPoint == null)
            {
                unit.ProjectileContactPoint = unit.transform;
                changed = true;
                Debug.Log("[Phase3Setup] gave the Sphere a projectile contact point");
            }

            if (changed)
                PrefabUtility.SaveAsPrefabAsset(root, SpherePrefab);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        return changed;
    }

    /// <summary>Lists the new tower and unit in the scene, and clears away the decorative Fire towers.</summary>
    static int UpdateScene()
    {
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        int changes = 0;

        var firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FirePrefab);
        var spherePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpherePrefab);

        // The decorations are instances of the Fire prefab, which is a working tower now:
        // left alone they would shoot for free.
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList())
        {
            if (t == null || !t.name.StartsWith("PREFAB Tower_Fire"))
                continue;
            Debug.Log("[Phase3Setup] removing decorative " + t.name);
            Object.DestroyImmediate(t.gameObject);
            changes++;
        }

        var gm = Object.FindFirstObjectByType<GameManager>();
        if (gm != null && firePrefab != null && !gm.Prefabs_Towers.Contains(firePrefab))
        {
            gm.Prefabs_Towers.Add(firePrefab);
            EditorUtility.SetDirty(gm);
            changes++;
            Debug.Log("[Phase3Setup] Fire tower added to the buildable towers");
        }

        var spawner = Object.FindFirstObjectByType<UnitSpawner>();
        if (spawner != null && spherePrefab != null && !spawner.UnitPrefabs.Contains(spherePrefab))
        {
            spawner.UnitPrefabs.Add(spherePrefab);
            EditorUtility.SetDirty(spawner);
            changes++;
            Debug.Log("[Phase3Setup] Sphere added to the spawnable units");
        }

        if (changes > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        return changes;
    }
}
