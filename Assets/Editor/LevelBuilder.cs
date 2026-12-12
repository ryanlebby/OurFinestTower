using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds a playable level scene from a text layout (Assets/Levels/*.json), so a new map
/// needs no editor work. It starts from Level_01 as a template, throws away its map and
/// lays down a new one, keeping the parts that are wired together: the camera, the HUD,
/// the GameManager, the spawner, the castle (which carries PlayerBase) and the UnitPath.
/// Run with tools/build-level.sh, or -executeMethod LevelBuilder.BuildFromCommandLine.
/// </summary>
public static class LevelBuilder
{
    const string Template = "Assets/Scenes/Level_01.unity";
    const string SceneFolder = "Assets/Scenes/";

    const string Grass = "Assets/Prefabs 2.0/Map Stuff/Tiles/Prefab_MapTile_Grass.prefab";
    const string Dirt = "Assets/Prefabs 2.0/Map Stuff/Tiles/Prefab_MapTile_Dirt.prefab";
    const string Water = "Assets/Prefabs 2.0/Map Stuff/Tiles/Prefab_MapTile_Water.prefab";
    const string Snow = "Assets/Prefabs 2.0/Map Stuff/Tiles/Prefab_MapTile_Snow.prefab";
    const string Forest = "Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Prefab_Forest.prefab";
    const string TowerBase = "Assets/Prefabs 2.0/Map Stuff/Decorations/TowerBase 1/Prefab_TowerBase1.prefab";
    const string Waypoint = "Assets/Prefabs 2.0/Pathing/Prefab_Waypoint.prefab";

    // Heights copied from Level_01: water sits low, decorations stand on the tiles.
    const float WaterY = -0.5f;
    const float ForestY = 1f;
    const float CastleY = 0.5f;
    const float WaypointY = 1f;

    public static void BuildFromCommandLine()
    {
        string layoutPath = null;
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-levelLayout")
                layoutPath = args[i + 1];

        bool ok = !string.IsNullOrEmpty(layoutPath) && Build(layoutPath);
        if (string.IsNullOrEmpty(layoutPath))
            Debug.LogError("[LevelBuilder] no -levelLayout <file> given");

        if (Application.isBatchMode)
            EditorApplication.Exit(ok ? 0 : 1);
    }

    /// <summary>Builds the scene described by a layout file. Returns false if it could not.</summary>
    public static bool Build(string layoutPath)
    {
        if (!File.Exists(layoutPath))
        {
            Debug.LogError("[LevelBuilder] no such layout: " + layoutPath);
            return false;
        }

        var layout = LevelLayout.FromJson(File.ReadAllText(layoutPath));
        var problems = layout.Validate();
        if (problems.Count > 0)
        {
            foreach (var problem in problems)
                Debug.LogError("[LevelBuilder] " + layout.name + ": " + problem);
            return false;
        }

        var pathCells = LevelLayout.ParseCells(layout.path, null, "path");
        var waypointCells = LevelLayout.ParseCells(layout.waypoints, null, "waypoints");
        var scene = EditorSceneManager.OpenScene(Template, OpenSceneMode.Single);

        var castle = FindByPrefabName("Prefab_Castle");
        var unitPath = Object.FindFirstObjectByType<UnitPath>();
        var grid = Object.FindFirstObjectByType<HexGrid>();
        var spawner = Object.FindFirstObjectByType<UnitSpawner>();
        if (castle == null || unitPath == null || grid == null || spawner == null)
        {
            Debug.LogError("[LevelBuilder] the template is missing its castle, path, hex grid or spawner");
            return false;
        }

        int removed = ClearMap();

        // Tiles: the path is dirt, water and snow where the layout says, grass everywhere else.
        var tiles = new Dictionary<Vector2Int, string>();
        for (int c = 0; c <= layout.cols; c++)
            for (int r = -layout.rows; r <= layout.rows; r++)
                if ((c + r) % 2 == 0)
                    tiles[new Vector2Int(c, r)] = Grass;

        foreach (var cell in LevelLayout.ParseCells(layout.water, null, "water"))
            tiles[cell] = Water;
        foreach (var cell in LevelLayout.ParseCells(layout.snow, null, "snow"))
            tiles[cell] = Snow;
        foreach (var cell in pathCells)
            tiles[cell] = Dirt;

        // Sorted, so that building the same layout twice gives the same scene file.
        foreach (var pair in tiles.OrderBy(t => t.Key.x).ThenBy(t => t.Key.y))
            Place(pair.Value, pair.Key, pair.Value == Water ? WaterY : 0f, grid);

        foreach (var cell in LevelLayout.ParseCells(layout.forest, null, "forest"))
            Place(Forest, cell, ForestY, grid);
        foreach (var cell in LevelLayout.ParseCells(layout.bases, null, "bases"))
            Place(TowerBase, cell, 0f, grid);

        // Units appear at the first cell of the path and walk to the castle, which stands on the last.
        spawner.transform.position = LevelLayout.WorldPosition(pathCells[0]);
        var end = pathCells[pathCells.Count - 1];
        castle.transform.position = LevelLayout.WorldPosition(end) + Vector3.up * CastleY;

        var waypoints = new List<Transform>();
        foreach (var cell in waypointCells)
        {
            var point = Place(Waypoint, cell, WaypointY, grid);
            if (point != null)
                waypoints.Add(point.transform);
        }

        var serialized = new SerializedObject(unitPath);
        var array = serialized.FindProperty("Waypoints");
        array.arraySize = waypoints.Count;
        for (int i = 0; i < waypoints.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        // The grid has to reach every tile, or towers cannot snap to the far ones.
        var gridObject = new SerializedObject(grid);
        gridObject.FindProperty("length").intValue = Mathf.CeilToInt(layout.cols * LevelLayout.ColumnStep) + 4;
        gridObject.FindProperty("width").intValue = Mathf.CeilToInt(layout.rows * LevelLayout.RowStep) + 4;
        gridObject.ApplyModifiedPropertiesWithoutUndo();

        PointCameraAtTheMap(layout);

        string scenePath = SceneFolder + layout.name + ".unity";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, scenePath);
        AddToBuildSettings(scenePath);

        Debug.Log(string.Format("[LevelBuilder] {0}: {1} tiles, {2} bases, {3} waypoints ({4} old objects cleared) -> {5}",
            layout.name, tiles.Count, layout.bases.Count, waypoints.Count, removed, scenePath));
        return true;
    }

    /// <summary>Removes the template's map: tiles, decorations, tower bases, roads and waypoints.</summary>
    static int ClearMap()
    {
        var doomed = new[] { "Prefab_MapTile", "Prefab_Forest", "Prefab_HEX_Decorations", "Prefab_TowerBase",
                             "Prefab_Road", "Prefab_Waypoint" };
        int removed = 0;

        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList())
        {
            if (transform == null)
                continue;

            var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
            string sourceName = source != null ? source.name : transform.name;
            if (doomed.Any(d => sourceName.StartsWith(d) || transform.name.StartsWith(d)))
            {
                Object.DestroyImmediate(transform.gameObject);
                removed++;
            }
        }
        return removed;
    }

    static GameObject Place(string prefabPath, Vector2Int cell, float y, HexGrid grid)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError("[LevelBuilder] missing prefab: " + prefabPath);
            return null;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = LevelLayout.WorldPosition(cell) + Vector3.up * y;

        // A prefab cannot point at a scene object, so the grid reference comes out empty:
        // wire it here, as the hand-built template has it, or the object throws on its first frame.
        foreach (var snap in instance.GetComponentsInChildren<SnapToHexGrid>(true))
        {
            var serialized = new SerializedObject(snap);
            serialized.FindProperty("grid").objectReferenceValue = grid;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        return instance;
    }

    static GameObject FindByPrefabName(string prefabName)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
            if (source != null && source.name == prefabName)
                return transform.gameObject;
        }
        return null;
    }

    /// <summary>
    /// Puts the camera where it can see the whole map, keeping the template's angle.
    /// The camera is orthographic, so framing means choosing a size, not a distance: the map's
    /// corners are measured in camera space and the size is the smallest that holds them all.
    /// </summary>
    static void PointCameraAtTheMap(LevelLayout layout)
    {
        var camera = Camera.main;
        if (camera == null)
            return;

        var rotation = camera.transform.rotation;
        var inverse = Quaternion.Inverse(rotation);
        var middle = new Vector3(layout.cols * LevelLayout.ColumnStep * 0.5f, 0f, 0f);

        float halfX = layout.cols * LevelLayout.ColumnStep * 0.5f + LevelLayout.ColumnStep;
        float halfZ = layout.rows * LevelLayout.RowStep + LevelLayout.RowStep;

        float up = 0f, across = 0f, depth = 0f;
        foreach (var corner in Corners(middle, halfX, halfZ))
        {
            var local = inverse * (corner - middle);
            up = Mathf.Max(up, Mathf.Abs(local.y));
            across = Mathf.Max(across, Mathf.Abs(local.x));
            depth = Mathf.Max(depth, Mathf.Abs(local.z));
        }

        // 16:9 is the reference shape; a little margin keeps the edge tiles off the screen border.
        const float Aspect = 16f / 9f;
        float size = Mathf.Max(up, across / Aspect) * 1.08f;

        var cameraObject = new SerializedObject(camera);
        cameraObject.FindProperty("orthographic").boolValue = true;
        cameraObject.FindProperty("orthographic size").floatValue = size;
        cameraObject.ApplyModifiedPropertiesWithoutUndo();

        camera.transform.position = middle - rotation * Vector3.forward * (depth + 50f);

        // The mouse wheel must be able to zoom back out to the whole map.
        var control = camera.GetComponent<CameraOrtho_MouseControl>();
        if (control != null && control.maxCamDistance < size)
        {
            var controlObject = new SerializedObject(control);
            controlObject.FindProperty("maxCamDistance").floatValue = size;
            controlObject.ApplyModifiedPropertiesWithoutUndo();
        }

        // Dragging the view works by raycasting a ground plane, which has to reach the map's edges.
        var plane = FindByPrefabName("Prefab_CameraRaycasts");
        if (plane != null)
        {
            plane.transform.position = new Vector3(middle.x, plane.transform.position.y, middle.z);
            float reach = Mathf.Max(halfX, halfZ) * 2f + 20f;
            plane.transform.localScale = new Vector3(reach / 10f, 1f, reach / 10f);
        }
    }

    static IEnumerable<Vector3> Corners(Vector3 middle, float halfX, float halfZ)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                for (int y = 0; y <= 1; y++)
                    yield return middle + new Vector3(x * halfX, y * 3f, z * halfZ);
    }

    static void AddToBuildSettings(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path))
            return;

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
