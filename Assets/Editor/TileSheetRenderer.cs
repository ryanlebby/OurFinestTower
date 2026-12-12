using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Renders a patch of each tile type side by side, in Level_01 so that the camera angle and the
/// light are the game's own rather than something flattering. Saves to Logs/Art/ and never saves
/// the scene. Run with -executeMethod TileSheetRenderer.Render.
/// </summary>
public static class TileSheetRenderer
{
    const string Scene = "Assets/Scenes/Level_01.unity";
    const string TileFolder = "Assets/Prefabs 2.0/Map Stuff/Tiles/";
    const string Out = "Logs/Art/";
    const float ColumnStep = 2.25f;
    const float RowStep = 1.2990381f;

    static readonly string[] Tiles =
    {
        "Prefab_MapTile_Grass", "Prefab_MapTile_Dirt", "Prefab_MapTile_Snow", "Prefab_MapTile_Water",
        "Prefab_MapTile_Desert", "Prefab_MapTile_Ash", "Prefab_MapTile_Swamp",
    };

    public static void Render()
    {
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);

        ClearMap();

        // A patch of each tile, laid left to right.
        float blockWidth = 4f * ColumnStep;
        for (int i = 0; i < Tiles.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TileFolder + Tiles[i] + ".prefab");
            if (prefab == null)
            {
                Debug.LogError("[TileSheet] missing " + Tiles[i]);
                continue;
            }

            for (int column = 0; column <= 2; column++)
            {
                for (int row = -2; row <= 2; row++)
                {
                    if ((column + row) % 2 != 0)
                        continue;

                    var tile = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    tile.transform.position = new Vector3(
                        i * blockWidth + column * ColumnStep,
                        Tiles[i].EndsWith("Water") ? -0.5f : 0f,
                        row * RowStep);
                }
            }
        }

        // The level's camera looks along a yaw, which would send a straight row off the side of
        // the frame; for a sheet the tiles are read better square on, at the same pitch.
        var camera = Camera.main;
        camera.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
        camera.orthographic = true;

        var middle = new Vector3((Tiles.Length - 1) * blockWidth * 0.5f + ColumnStep, 0f, 0f);
        Directory.CreateDirectory(Out);

        camera.orthographicSize = 9.6f;
        camera.transform.position = middle - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "tile-sheet.png", 1920, 620);

        // And a closer look at the three new ones.
        camera.orthographicSize = 4.6f;
        camera.transform.position = new Vector3(5f * blockWidth + ColumnStep, 0f, 0f)
                                    - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "tile-closeup.png", 1280, 720);

        Debug.Log("[TileSheet] rendered " + Tiles.Length + " tile types");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>Takes the map out of the template scene, keeping the light and the camera.</summary>
    static void ClearMap()
    {
        var doomed = new[] { "Prefab_MapTile", "Prefab_Forest", "Prefab_HEX_Decorations", "Prefab_TowerBase",
                             "Prefab_Road", "Prefab_Waypoint", "Prefab_Castle", "HEX_Decorations" };

        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList())
        {
            if (transform == null)
                continue;

            var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
            string name = source != null ? source.name : transform.name;
            if (doomed.Any(d => name.StartsWith(d) || transform.name.StartsWith(d)))
                Object.DestroyImmediate(transform.gameObject);
        }
    }

    /// <summary>
    /// A small map in each biome - ground, a dirt road, water, forest and a tower base - shot at
    /// the angle the game is played from. A sheet of tiles says whether a texture fits the mesh;
    /// this says whether the biome holds together as a place.
    /// </summary>
    public static void RenderDioramas()
    {
        string[] biomes = { "Grass", "Desert", "Ash", "Swamp" };

        foreach (var biome in biomes)
        {
            EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            ClearMap();
            BuildPatch(biome);

            var camera = Camera.main;
            camera.transform.rotation = Quaternion.Euler(38.07f, 118.6f, 0f);
            camera.orthographic = true;
            camera.orthographicSize = 6.4f;
            camera.transform.position = new Vector3(3f * ColumnStep, 0f, 0f)
                                        - camera.transform.rotation * Vector3.forward * 60f;

            Directory.CreateDirectory(Out);
            Shoot(camera, Out + "diorama-" + biome.ToLower() + ".png", 1000, 760);
        }

        Debug.Log("[TileSheet] rendered " + biomes.Length + " dioramas");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    static void BuildPatch(string biome)
    {
        var ground = Load(TileFolder + "Prefab_MapTile_" + biome + ".prefab");
        var dirt = Load(TileFolder + "Prefab_MapTile_Dirt.prefab");
        var water = Load(TileFolder + "Prefab_MapTile_Water.prefab");
        var forest = Load("Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Prefab_Forest.prefab");
        var towerBase = Load("Assets/Prefabs 2.0/Map Stuff/Decorations/TowerBase 1/Prefab_TowerBase1.prefab");

        var road = new[] { "0,0", "1,1", "2,2", "3,1", "4,0", "5,-1", "6,-2" };
        var pond = new[] { "1,-3", "2,-4", "3,-3", "2,-2" };
        var trees = new[] { "0,4", "1,3", "4,4", "5,3", "6,2" };
        var bases = new[] { "2,0", "4,2" };

        for (int column = 0; column <= 6; column++)
        {
            for (int row = -4; row <= 4; row++)
            {
                if ((column + row) % 2 != 0)
                    continue;

                string cell = column + "," + row;
                var prefab = System.Array.IndexOf(road, cell) >= 0 ? dirt
                           : System.Array.IndexOf(pond, cell) >= 0 ? water
                           : ground;

                Place(prefab, column, row, prefab == water ? -0.5f : 0f);
            }
        }

        foreach (var cell in trees)
            Place(forest, Column(cell), Row(cell), 1f);
        foreach (var cell in bases)
            Place(towerBase, Column(cell), Row(cell), 0f);
    }

    static int Column(string cell) { return int.Parse(cell.Split(',')[0]); }
    static int Row(string cell) { return int.Parse(cell.Split(',')[1]); }

    static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            Debug.LogError("[TileSheet] missing " + path);
        return prefab;
    }

    static void Place(GameObject prefab, int column, int row, float y)
    {
        if (prefab == null)
            return;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = new Vector3(column * ColumnStep, y, row * RowStep);
    }

    static void Shoot(Camera camera, string path, int width, int height)
    {
        var target = new RenderTexture(width, height, 24);
        var was = camera.targetTexture;
        camera.targetTexture = target;
        camera.Render();

        RenderTexture.active = target;
        var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        shot.Apply();

        File.WriteAllBytes(path, shot.EncodeToPNG());

        RenderTexture.active = null;
        camera.targetTexture = was;
        Object.DestroyImmediate(target);
        Debug.Log("[TileSheet] wrote " + path);
    }
}
