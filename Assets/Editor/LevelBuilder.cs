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

    // The generated base: a hexagon the shape of the cell it sits on, where the 2018 one was a
    // round pad with a tower stamped on it, turned to a random angle. It also starts at its own
    // origin rather than a tile's height above it, so it is placed on the tile top like the rest.
    const string TowerBase = "Prefab_TowerBase_Gen";
    const string Waypoint = "Prefab_Waypoint";

    // The template's own castle is the 2018 building: one square keep with four corner towers in
    // a single mesh, 8.2 across, which covers its own hex and the six around it. Generated levels
    // get the hex castle instead - a keep the size of one tile, with its gate on a flat face - so
    // a layout can put a tower base on the cell next door, where a level wants its last defence.
    const string Castle = "Prefab_Castle_Hex";

    // Heights copied from Level_01: water sits low, decorations stand on the tiles.
    const float WaterY = -0.5f;
    const float ForestY = 1f;
    const float CastleY = 1f;        // the hex castle's pivot is its base, and a tile's top is 1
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

        // By its component, not its name: the template's castle has been swapped once already
        // and may be again, and this is how the game itself finds it at runtime.
        var standing = Object.FindFirstObjectByType<PlayerBase>();
        var castle = standing == null ? null : standing.gameObject;
        var unitPath = Object.FindFirstObjectByType<UnitPath>();
        var grid = Object.FindFirstObjectByType<HexGrid>();
        var spawner = Object.FindFirstObjectByType<UnitSpawner>();
        if (castle == null || unitPath == null || grid == null || spawner == null)
        {
            Debug.LogError("[LevelBuilder] the template is missing its castle, path, hex grid or spawner");
            return false;
        }

        castle = SwapInTheCastle(castle, unitPath, grid);
        if (castle == null)
            return false;

        int removed = ClearMap();
        string biome = layout.BiomeOrGrass();

        // Tiles: the path is the biome's road, water and snow where the layout says, its ground
        // everywhere else.
        var tiles = new Dictionary<Vector2Int, string>();
        for (int c = 0; c <= layout.cols; c++)
            for (int r = -layout.rows; r <= layout.rows; r++)
                if ((c + r) % 2 == 0)
                    tiles[new Vector2Int(c, r)] = LevelLayout.GroundTile(biome);

        string water = LevelLayout.WaterTile(biome);
        foreach (var cell in LevelLayout.ParseCells(layout.water, null, "water"))
            tiles[cell] = water;
        foreach (var cell in LevelLayout.ParseCells(layout.snow, null, "snow"))
            tiles[cell] = LevelLayout.SnowTile();
        foreach (var cell in pathCells)
            tiles[cell] = LevelLayout.RoadTile(biome);

        // Sorted, so that building the same layout twice gives the same scene file.
        var hills = layout.Hills();
        string cliff = LevelLayout.CliffTile(biome);
        int stacked = 0;

        foreach (var pair in tiles.OrderBy(t => t.Key.x).ThenBy(t => t.Key.y))
        {
            int height;
            if (!hills.TryGetValue(pair.Key, out height))
                height = 0;

            // A hill is a stack: cliff tiles from the ground up, the cell's own tile on top.
            // Only the sides of the ones underneath are ever seen.
            for (int step = 0; step < height; step++)
            {
                Place(cliff, pair.Key, step, grid);
                stacked++;
            }

            Place(pair.Value, pair.Key, pair.Value == water ? WaterY : height, grid);
        }

        foreach (var cell in LevelLayout.ParseCells(layout.forest, null, "forest"))
            Place(LevelLayout.ScatterOn(biome, cell), cell, ForestY + layout.HeightAt(cell), grid);
        foreach (var cell in LevelLayout.ParseCells(layout.bases, null, "bases"))
            Place(TowerBase, cell, ForestY + layout.HeightAt(cell), grid);

        // Units appear at the first cell of the path and walk to the castle, which stands on the last.
        spawner.transform.position = LevelLayout.WorldPosition(pathCells[0]);
        var end = pathCells[pathCells.Count - 1];
        castle.transform.position = LevelLayout.WorldPosition(end) + Vector3.up * CastleY;
        FaceTheRoad(castle, LevelLayout.WorldPosition(pathCells[pathCells.Count - 2]) - LevelLayout.WorldPosition(end));

        if (!CastleHasRoom(castle, layout))
            return false;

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

        Debug.Log(string.Format("[LevelBuilder] {0} ({1}): {2} tiles + {3} stacked under {4} hills, {5} bases, {6} waypoints ({7} old objects cleared) -> {8}",
            layout.name, biome, tiles.Count, stacked, hills.Count, layout.bases.Count, waypoints.Count, removed, scenePath));
        return true;
    }

    /// <summary>
    /// Turns the castle so its gate faces the way the units come from. In the hand-built Level_01
    /// the castle stands at 90 degrees with the road arriving from the north, which puts the gate
    /// along the model's own -X; everything else here follows from that one measurement.
    /// </summary>
    static void FaceTheRoad(GameObject castle, Vector3 towardsTheRoad)
    {
        towardsTheRoad.y = 0f;
        if (towardsTheRoad.sqrMagnitude < 0.001f)
            return;

        float yaw = Mathf.Atan2(towardsTheRoad.z, -towardsTheRoad.x) * Mathf.Rad2Deg;
        castle.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    /// <summary>
    /// The castle is a building, not a tile: it covers its neighbours as well as its own hex.
    /// Anything the layout puts under it would be half swallowed, so measure the model and say
    /// which cells are not free, rather than leave it to be noticed in a screenshot.
    /// </summary>
    static bool CastleHasRoom(GameObject castle, LevelLayout layout)
    {
        // Measured in the castle's own space, not the world's: a world-aligned box around a castle
        // turned to face a diagonal road is half as big again as the building, and would start
        // refusing cells for no reason other than which way the gate points.
        var footprint = new Bounds();
        bool first = true;
        foreach (var filter in castle.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null)
                continue;

            var box = filter.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var at = box.center + Vector3.Scale(box.extents, new Vector3(
                    (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                var inCastle = castle.transform.InverseTransformPoint(filter.transform.TransformPoint(at));

                if (first) { footprint = new Bounds(inCastle, Vector3.zero); first = false; }
                else footprint.Encapsulate(inCastle);
            }
        }

        // 0.3 is measured against the hand-built Level_01, which keeps the castle's six neighbours
        // clear but puts a forest two columns out, 4.5 away. That is the line this draws too.
        const float Clearance = 0.3f;
        var clashes = new List<string>();

        foreach (var what in new[] { "bases", "forest" })
        {
            var cells = LevelLayout.ParseCells(what == "bases" ? layout.bases : layout.forest, null, what);
            foreach (var cell in cells)
            {
                var at = castle.transform.InverseTransformPoint(LevelLayout.WorldPosition(cell));
                if (Mathf.Abs(at.x - footprint.center.x) < footprint.extents.x + Clearance &&
                    Mathf.Abs(at.z - footprint.center.z) < footprint.extents.z + Clearance)
                    clashes.Add(what + " " + cell.x + "," + cell.y);
            }
        }

        var scale = castle.transform.lossyScale;
        Debug.Log(string.Format("[LevelBuilder] the castle covers {0:0.0} across by {1:0.0} deep",
            footprint.size.x * scale.x, footprint.size.z * scale.z));

        foreach (var clash in clashes)
            Debug.LogError("[LevelBuilder] " + layout.name + ": " + clash + " stands inside the castle");

        return clashes.Count == 0;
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

    /// <summary>
    /// Finds a prefab by name, wherever it lives. The layout names what it wants - a desert road,
    /// a clump of reeds - and the folders are this method's problem, not the level format's.
    /// </summary>
    static readonly Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();

    static GameObject Prefab(string name)
    {
        GameObject prefab;
        if (found.TryGetValue(name, out prefab))
            return prefab;

        foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != name)
                continue;       // FindAssets matches loosely: Water also finds Water_Desert

            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            break;
        }

        found[name] = prefab;
        return prefab;
    }

    static GameObject Place(string prefabName, Vector2Int cell, float y, HexGrid grid)
    {
        var prefab = Prefab(prefabName);
        if (prefab == null)
        {
            Debug.LogError("[LevelBuilder] no prefab named " + prefabName);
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

    /// <summary>
    /// Puts the hex castle where the template's castle stood, keeping its health and the name the
    /// scene knows it by. Nothing in the scene holds a reference to the castle except UnitPath,
    /// which is re-wired here; the game itself finds it by type and by tag at runtime.
    /// </summary>
    static GameObject SwapInTheCastle(GameObject old, UnitPath unitPath, HexGrid grid)
    {
        var prefab = Prefab(Castle);
        if (prefab == null)
        {
            Debug.LogError("[LevelBuilder] no " + Castle + " - run tools/make-castle.sh first");
            return null;
        }

        var wasThere = old.GetComponent<PlayerBase>();
        var castle = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        castle.name = old.name;
        castle.transform.position = old.transform.position;

        var health = castle.GetComponent<PlayerBase>();
        if (wasThere != null && health != null)
            health.maxHealth = wasThere.maxHealth;
        if (unitPath != null)
            unitPath.PlayerBase = health;

        // Same as any placed prefab: the grid reference cannot travel in the prefab, so it is
        // wired here or the castle throws on its first frame.
        foreach (var snap in castle.GetComponentsInChildren<SnapToHexGrid>(true))
        {
            var serialized = new SerializedObject(snap);
            serialized.FindProperty("grid").objectReferenceValue = grid;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        Object.DestroyImmediate(old);
        return castle;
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

        float tallest = 3f;
        foreach (var height in layout.Hills().Values)
            tallest = Mathf.Max(tallest, height + 1f);

        float up = 0f, across = 0f, depth = 0f;
        foreach (var corner in Corners(middle, halfX, halfZ, tallest))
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

    static IEnumerable<Vector3> Corners(Vector3 middle, float halfX, float halfZ, float tallest)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                for (int y = 0; y <= 1; y++)
                    yield return middle + new Vector3(x * halfX, y * tallest, z * halfZ);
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
