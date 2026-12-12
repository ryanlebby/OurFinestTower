using System.Collections.Generic;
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
    const string DoodadFolder = "Assets/Prefabs 2.0/Map Stuff/Decorations/Generated/";
    const string Out = "Logs/Art/";
    const float ColumnStep = 2.25f;
    const float RowStep = 1.2990381f;
    const float TileTop = 1f;       // where a tile at y=0 has its flat top, as the 2018 forest sits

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
        // "Prefab_Tower" covers the bases and the generated towers; the 2018 fire tower is the one
        // prefab that shouts its name, so it needs its own line.
        var doomed = new[] { "Prefab_MapTile", "Prefab_Forest", "Prefab_HEX_Decorations", "Prefab_Tower",
                             "PREFAB Tower", "Prefab_Projectile", "Prefab_DarkMatter", "Prefab_Arrow",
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

    /// <summary>
    /// The 2018 castle and the generated hex castle side by side, each on one tile with a road
    /// arriving at it and a tower base on the cell next door - which is the comparison that
    /// matters, because the old one covers that cell and the new one does not.
    /// Run with -executeMethod TileSheetRenderer.RenderCastles.
    /// </summary>
    public static void RenderCastles()
    {
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        ClearMap();

        var ground = Load(TileFolder + "Prefab_MapTile_Grass.prefab");
        var dirt = Load(TileFolder + "Prefab_MapTile_Dirt.prefab");
        var towerBase = Load("Assets/Prefabs 2.0/Towers/Generated/Prefab_TowerBase_Gen.prefab");
        var forest = Load("Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Prefab_Forest.prefab");

        var castles = new[]
        {
            Load("Assets/Prefabs 2.0/Map Stuff/Decorations/Castle/Prefab_Castle.prefab"),
            Load(DoodadFolder + "Prefab_Castle_Hex.prefab"),
        };
        // The 2018 castle's pivot sits half a tile low; the generated one stands on the tile top.
        var feet = new[] { 0.5f, TileTop };

        const int Apart = 8;        // columns between the two, far enough that neither reaches the other
        for (int i = 0; i < castles.Length; i++)
        {
            for (int column = -2; column <= 2; column++)
            {
                for (int row = -4; row <= 4; row++)
                {
                    if ((column + row) % 2 != 0)
                        continue;

                    // The road comes up from the south, so the gate faces the camera.
                    bool isRoad = column == 0 && row <= -2;
                    Place(isRoad ? dirt : ground, column + i * Apart, row, 0f);
                }
            }

            Place(towerBase, 1 + i * Apart, 1, TileTop);
            Place(towerBase, -1 + i * Apart, 1, TileTop);
            Place(forest, 2 + i * Apart, -2, TileTop);

            var castle = Place(castles[i], i * Apart, 0, feet[i]);
            castle.transform.rotation = Quaternion.Euler(0f, -90f, 0f);      // local -X looks at -Z
        }

        var camera = Camera.main;
        camera.transform.rotation = Quaternion.Euler(30f, 0f, 0f);
        camera.orthographic = true;
        Directory.CreateDirectory(Out);

        var middle = new Vector3(Apart * 0.5f * ColumnStep, 1f, 0f);
        camera.orthographicSize = 7.4f;
        camera.transform.position = middle - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "castle-compare.png", 1600, 800);

        camera.orthographicSize = 3.4f;
        camera.transform.position = new Vector3(Apart * ColumnStep, 1.4f, 0f)
                                    - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "castle-hex.png", 1100, 900);

        // And from the playing angle, which is the only one that counts in the end.
        camera.transform.rotation = Quaternion.Euler(38.07f, 118.6f, 0f);
        camera.orthographicSize = 4.6f;
        camera.transform.position = new Vector3(Apart * ColumnStep, 1.2f, 0f)
                                    - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "castle-hex-angle.png", 1100, 900);

        Debug.Log("[TileSheet] rendered the castle comparison");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>
    /// Level_01 as it stands and as it would stand with the hex castle, from the same two camera
    /// positions, so the swap can be judged before it is made. The scene is never saved.
    /// Run with -executeMethod TileSheetRenderer.RenderLevelOneCastle.
    /// </summary>
    public static void RenderLevelOneCastle()
    {
        Directory.CreateDirectory(Out);

        foreach (var swap in new[] { false, true })
        {
            EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);

            var castle = Object.FindFirstObjectByType<PlayerBase>().gameObject;
            var stood = castle.transform.position;
            var faced = castle.transform.rotation;
            Debug.Log("[TileSheet] Level_01's castle stands at " + stood.ToString("0.00")
                      + " facing " + faced.eulerAngles.y.ToString("0.0"));

            if (swap)
            {
                var prefab = Load(DoodadFolder + "Prefab_Castle_Hex.prefab");
                var hex = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                // Both castles keep their gate on local -X, so the old one's facing carries over.
                // Only the foot differs: the 2018 castle's pivot sits half a tile low.
                hex.transform.position = new Vector3(stood.x, TileTop, stood.z);
                hex.transform.rotation = faced;
                Object.DestroyImmediate(castle);
                castle = hex;
            }

            string tag = swap ? "hex" : "2018";

            // The whole map, from the camera the level is played with.
            var camera = Camera.main;
            Shoot(camera, Out + "level01-" + tag + "-map.png", 1280, 720);

            // And a close look at the castle, at the same angle.
            camera.orthographic = true;
            camera.orthographicSize = 5.2f;
            camera.transform.position = castle.transform.position + Vector3.up * 0.5f
                                        - camera.transform.rotation * Vector3.forward * 60f;
            Shoot(camera, Out + "level01-" + tag + "-castle.png", 1100, 900);
        }

        Debug.Log("[TileSheet] rendered Level_01 with both castles");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>
    /// The three towers, generated ones in front and the 2018 ones behind, each on a base on a
    /// tile. Run with -executeMethod TileSheetRenderer.RenderTowers.
    /// </summary>
    public static void RenderTowers()
    {
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        ClearMap();

        var ground = Load(TileFolder + "Prefab_MapTile_Grass.prefab");
        var towerBase = Load("Assets/Prefabs 2.0/Towers/Generated/Prefab_TowerBase_Gen.prefab");

        const string Gen = "Assets/Prefabs 2.0/Towers/Generated/";
        const string Old = "Assets/Prefabs 2.0/Towers/";
        var pairs = new[]
        {
            new[] { Gen + "Prefab_Tower_Ballista_Gen.prefab", Old + "Ballista Tower/Prefab_Tower_Ballista.prefab" },
            new[] { Gen + "Prefab_Tower_Mystic_Gen.prefab", Old + "Mystic Tower/Prefab_Tower_Mystic.prefab" },
            new[] { Gen + "Prefab_Tower_Fire_Gen.prefab", Old + "Fire Tower/PREFAB Tower_Fire.prefab" },
        };

        // The base's spawn point is 1.5 above the base, which is where a tower's own foot goes.
        const float OnTheBase = 1.5f;

        for (int i = 0; i < pairs.Length; i++)
        {
            int column = i * 2;
            for (int row = -2; row <= 4; row += 2)
            {
                Place(ground, column, row, 0f);
                Place(ground, column + 1, row + 1, 0f);
            }

            // Two cells apart, not one: a tower is tall enough that neighbouring rows pile up on
            // top of each other in a flat shot, and the pair stops reading as a pair.
            Place(towerBase, column, 0, TileTop);
            Place(towerBase, column, 4, TileTop);

            var fresh = LoadIfThere(pairs[i][0]);
            if (fresh != null)
                Place(fresh, column, 0, OnTheBase);

            var was = LoadIfThere(pairs[i][1]);
            if (was != null)
                Place(was, column, 4, OnTheBase);
        }

        var camera = Camera.main;
        camera.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;
        camera.transform.position = new Vector3(2f * ColumnStep, 1.8f, 2f * RowStep)
                                    - camera.transform.rotation * Vector3.forward * 60f;

        Directory.CreateDirectory(Out);
        Shoot(camera, Out + "tower-sheet.png", 1500, 850);

        // And at the angle the game is played from.
        camera.transform.rotation = Quaternion.Euler(38.07f, 118.6f, 0f);
        camera.orthographicSize = 5.6f;
        camera.transform.position = new Vector3(2f * ColumnStep, 1.6f, 2f * RowStep)
                                    - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "tower-sheet-angle.png", 1500, 850);

        // The two projectiles, held still and close up. The arrow is drawn along +Z because Arrow
        // does LookAt every frame, so it is turned side on here to be seen at all.
        ClearMap();
        const string Made = "Assets/Prefabs 2.0/Towers/Generated/";
        for (int row = -1; row <= 1; row += 2)
            for (int column = -1; column <= 1; column += 2)
                Place(ground, column, row, 0f);

        var arrow = LoadIfThere(Made + "Prefab_Projectile_Arrow_Gen.prefab");
        if (arrow != null)
        {
            var shot = Place(arrow, 0, 0, 1.9f, -0.62f);
            shot.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        }

        var orb = LoadIfThere(Made + "Prefab_Projectile_DarkMatter_Gen.prefab");
        if (orb != null)
            Place(orb, 0, 0, 1.9f, 0.62f);

        camera.transform.rotation = Quaternion.Euler(12f, 0f, 0f);
        camera.orthographicSize = 0.42f;
        camera.transform.position = new Vector3(0f, 1.9f, 0f)
                                    - camera.transform.rotation * Vector3.forward * 60f;
        Shoot(camera, Out + "projectiles.png", 1200, 500);

        Debug.Log("[TileSheet] rendered the towers and both projectiles");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>
    /// The Ballista at four moments of its firing clip, left to right, by sampling the generated
    /// animation rather than playing it. If the string and the bow do not move across these four,
    /// the clip is not driving the parts it names.
    /// Run with -executeMethod TileSheetRenderer.RenderBallistaShot.
    /// </summary>
    public static void RenderBallistaShot()
    {
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        ClearMap();

        var ground = Load(TileFolder + "Prefab_MapTile_Grass.prefab");
        var towerBase = Load("Assets/Prefabs 2.0/Towers/Generated/Prefab_TowerBase_Gen.prefab");
        var prefab = Load("Assets/Prefabs 2.0/Towers/Generated/Prefab_Tower_Ballista_Gen.prefab");
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            "Assets/Prefabs 2.0/Towers/Generated/Anim_Ballista_Fire.anim");

        if (prefab == null || clip == null)
        {
            Debug.LogError("[TileSheet] no ballista or no Fire clip to sample");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        // Spanned, loosed, and reloading: the three moments that say whether the clip drives the
        // parts it names, and in which order.
        float[] moments = { 0f, 0.06f, 0.30f };

        AnimationMode.StartAnimationMode();
        for (int i = 0; i < moments.Length; i++)
        {
            int column = i * 2;
            for (int row = -2; row <= 2; row += 2)
                Place(ground, column, row, 0f);
            Place(towerBase, column, 0, TileTop);

            var tower = Place(prefab, column, 0, 1.5f);
            // Three quarters on, not square side on: at a right angle the bow's limbs point into
            // the screen and the machine reads as a plank. This keeps the limbs across the frame
            // and still leaves the string's travel a sideways move rather than one into the page.
            tower.transform.rotation = Quaternion.Euler(0f, -60f, 0f);

            // The clip drives the children of the object the Animator sits on, which is the bow,
            // not the root: sampling the root would look for "String" one level too high.
            var bow = tower.transform.Find("Ballista");
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(bow.gameObject, clip, moments[i]);
            AnimationMode.EndSampling();
        }

        var camera = Camera.main;
        camera.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
        camera.orthographic = true;
        camera.orthographicSize = 2.9f;
        camera.transform.position = new Vector3(2f * ColumnStep, 2.5f, 0f)
                                    - camera.transform.rotation * Vector3.forward * 60f;

        Directory.CreateDirectory(Out);
        Shoot(camera, Out + "ballista-shot.png", 1500, 700);
        AnimationMode.StopAnimationMode();

        Debug.Log("[TileSheet] rendered the ballista's shot at " + moments.Length + " moments");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>What stands on the ground in each biome, and what its water looks like.</summary>
    static string[] ScatterFor(string biome)
    {
        switch (biome)
        {
            case "Desert": return new[] { "Cacti", "DesertRocks" };
            case "Ash": return new[] { "BurntTrunks", "Obsidian" };
            case "Swamp": return new[] { "Reeds", "Stumps" };
            default: return new string[0];      // grass keeps the 2018 pine forest
        }
    }

    static void BuildPatch(string biome)
    {
        var ground = Load(TileFolder + "Prefab_MapTile_" + biome + ".prefab");
        var dirt = LoadIfThere(TileFolder + "Prefab_MapTile_" + biome + "Road.prefab")
                   ?? Load(TileFolder + "Prefab_MapTile_Dirt.prefab");
        var water = LoadIfThere(TileFolder + "Prefab_MapTile_Water_" + biome + ".prefab")
                    ?? Load(TileFolder + "Prefab_MapTile_Water.prefab");
        var towerBase = Load("Assets/Prefabs 2.0/Towers/Generated/Prefab_TowerBase_Gen.prefab");

        var scatter = ScatterFor(biome)
            .Select(name => Load(DoodadFolder + "Prefab_Doodad_" + name + ".prefab"))
            .ToArray();
        if (scatter.Length == 0)
            scatter = new[] { Load("Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Prefab_Forest.prefab") };

        var road = new[] { "0,0", "1,1", "2,2", "3,1", "4,0", "5,-1", "6,-2" };
        var hills = new Dictionary<string, int> { { "0,2", 1 }, { "1,3", 2 }, { "2,4", 3 }, { "3,3", 2 }, { "1,-1", 1 } };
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

                int height;
                hills.TryGetValue(cell, out height);
                var cliff = Load(TileFolder + LevelLayout.CliffTile(biome.ToLower()) + ".prefab");
                for (int step = 0; step < height; step++)
                    Place(cliff, column, row, step);

                Place(prefab, column, row, prefab == water ? -0.5f : height);
            }
        }

        for (int i = 0; i < trees.Length; i++)
        {
            int height;
            hills.TryGetValue(trees[i], out height);
            Place(scatter[i % scatter.Length], Column(trees[i]), Row(trees[i]), TileTop + height);
        }
        foreach (var cell in bases)
            Place(towerBase, Column(cell), Row(cell), TileTop);
    }

    static int Column(string cell) { return int.Parse(cell.Split(',')[0]); }
    static int Row(string cell) { return int.Parse(cell.Split(',')[1]); }

    /// <summary>
    /// Every doodad once, each on a patch of the biome it belongs to, square on to the camera.
    /// This is the sheet to look at when judging the shapes themselves; the dioramas say whether
    /// they sit in a place. Run with -executeMethod TileSheetRenderer.RenderDoodads.
    /// </summary>
    public static void RenderDoodads()
    {
        string[,] doodads =
        {
            { "Cacti", "Desert" }, { "DesertRocks", "Desert" },
            { "BurntTrunks", "Ash" }, { "Obsidian", "Ash" },
            { "Reeds", "Swamp" }, { "Stumps", "Swamp" },
        };

        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        ClearMap();

        float blockWidth = 3f * ColumnStep;
        for (int i = 0; i < doodads.GetLength(0); i++)
        {
            var ground = Load(TileFolder + "Prefab_MapTile_" + doodads[i, 1] + ".prefab");
            var doodad = Load(DoodadFolder + "Prefab_Doodad_" + doodads[i, 0] + ".prefab");
            float x = i * blockWidth;

            for (int column = 0; column <= 1; column++)
            {
                for (int row = -1; row <= 1; row++)
                {
                    if ((column + row) % 2 != 0)
                        continue;

                    Place(ground, column, row, 0f, x);
                }
            }

            Place(doodad, 0, 0, TileTop, x);
        }

        var camera = Camera.main;
        camera.transform.rotation = Quaternion.Euler(24f, 0f, 0f);  // flatter, to see the silhouettes
        camera.orthographic = true;
        camera.orthographicSize = 5.0f;
        camera.transform.position = new Vector3((doodads.GetLength(0) - 1) * blockWidth * 0.5f + ColumnStep * 0.5f, 1.3f, 0f)
                                    - camera.transform.rotation * Vector3.forward * 60f;

        Directory.CreateDirectory(Out);
        Shoot(camera, Out + "doodad-sheet.png", 1920, 480);

        Debug.Log("[TileSheet] rendered " + doodads.GetLength(0) + " doodads");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>
    /// The sample level, shot once in each biome. It opens the built scene and swaps the
    /// materials and the scatter rather than building three more levels: the map, the camera and
    /// the castle are the ones the game plays, and nothing is saved, so no scene is left behind.
    /// Run with -executeMethod TileSheetRenderer.RenderBiomePreviews.
    /// </summary>
    public static void RenderBiomePreviews()
    {
        const string Sample = "Assets/Scenes/Level_03.unity";
        string[] biomes = { "desert", "ash", "swamp" };
        Directory.CreateDirectory(Out);

        foreach (var biome in biomes)
        {
            EditorSceneManager.OpenScene(Sample, OpenSceneMode.Single);

            var swap = new Dictionary<string, Material> {
                { LevelLayout.GroundTile("desert"), MaterialOf(LevelLayout.GroundTile(biome)) },
                { LevelLayout.RoadTile("desert"), MaterialOf(LevelLayout.RoadTile(biome)) },
                { LevelLayout.WaterTile("desert"), MaterialOf(LevelLayout.WaterTile(biome)) },
            };

            foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList())
            {
                if (transform == null || transform.parent != null)
                    continue;

                var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
                if (source == null)
                    continue;

                Material material;
                if (swap.TryGetValue(source.name, out material) && material != null)
                {
                    foreach (var renderer in transform.GetComponentsInChildren<MeshRenderer>(true))
                        renderer.sharedMaterial = material;
                }
                else if (source.name.StartsWith("Prefab_Doodad_"))
                {
                    var cell = new Vector2Int(Mathf.RoundToInt(transform.position.x / ColumnStep),
                                              Mathf.RoundToInt(transform.position.z / RowStep));
                    var stand = AssetDatabase.LoadAssetAtPath<GameObject>(
                        DoodadFolder + LevelLayout.ScatterOn(biome, cell) + ".prefab");
                    if (stand != null)
                    {
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(stand);
                        instance.transform.position = transform.position;
                    }
                    Object.DestroyImmediate(transform.gameObject);
                }
            }

            var camera = Camera.main;
            Shoot(camera, Out + "level-" + biome + ".png", 1280, 720);

            // And again close in on the southern massif, at about the zoom the game is played at:
            // framing a whole map leaves a step of height only a dozen pixels tall.
            float wide = camera.orthographicSize;
            var massif = new Vector3(7f * ColumnStep, 0f, -7f * RowStep);
            camera.orthographicSize = wide * 0.45f;
            camera.transform.position = massif - camera.transform.rotation * Vector3.forward * 60f;
            Shoot(camera, Out + "level-" + biome + "-close.png", 1280, 720);

            // And the castle, which has to stand clear of everything and face the road.
            var keep = new Vector3(12f * ColumnStep, 0f, 2f * RowStep);
            camera.orthographicSize = wide * 0.3f;
            camera.transform.position = keep - camera.transform.rotation * Vector3.forward * 60f;
            Shoot(camera, Out + "level-" + biome + "-castle.png", 1280, 720);
        }

        Debug.Log("[TileSheet] previewed " + biomes.Length + " biomes on the sample level");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    static Material MaterialOf(string prefabName)
    {
        foreach (var guid in AssetDatabase.FindAssets(prefabName + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) != prefabName)
                continue;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var renderer = prefab != null ? prefab.GetComponentInChildren<MeshRenderer>(true) : null;
            return renderer != null ? renderer.sharedMaterial : null;
        }

        Debug.LogError("[TileSheet] no prefab named " + prefabName);
        return null;
    }

    static GameObject LoadIfThere(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static GameObject Load(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
            Debug.LogError("[TileSheet] missing " + path);
        return prefab;
    }

    static GameObject Place(GameObject prefab, int column, int row, float y, float offsetX = 0f)
    {
        if (prefab == null)
            return null;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.transform.position = new Vector3(offsetX + column * ColumnStep, y, row * RowStep);
        return instance;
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
