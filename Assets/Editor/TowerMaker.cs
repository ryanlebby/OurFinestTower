using System.Collections.Generic;
using LowPolyArt;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the three towers out of the same kit as the doodads and the castle, so they belong to
/// the map they stand on instead of to the asset store.
///
/// The gameplay scripts are not touched. They have a contract with the prefab and it is kept:
/// <see cref="Ballista"/> wants an Animator on the object that carries the Tower component and
/// plays a state called "Fire"; <see cref="TowerStand"/> wants a Rotator object to turn in Y;
/// <see cref="Tower"/> fires from a ProjectileSpawnPoint. Everything that moves is its own child
/// object for that reason - a tower built as one mesh could not aim, draw or turn.
///
/// Run with -executeMethod TowerMaker.MakeAll, or tools/make-towers.sh.
/// </summary>
public static class TowerMaker
{
    const string Folder = "Assets/Prefabs 2.0/Towers/Generated/";
    const string TemplateMaterial = "Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Mat_Forest.mat";
    const string OldFolder = "Assets/Prefabs 2.0/Towers/";
    const int Swatches = 4;
    const float OutlineWidth = 0.018f;

    const int Stone = 0, StoneDark = 1, StoneLight = 2, Timber = 3;
    const int TimberDark = 4, Iron = 5, IronDark = 6, Cord = 7;
    const int Crystal = 8, CrystalDark = 9, Glow = 10, Ember = 11;
    const int Coal = 12, Brass = 13, Moss = 14, Shadow = 15;

    // Mixed cold, like the castle's: the level's light passes a flat grey at about 1 : 0.75 : 0.72,
    // so anything mixed neutral comes out pink. These are the colours that land where the 2018
    // stonework does.
    static readonly Color[] Palette =
    {
        new Color(0.40f, 0.55f, 0.66f), new Color(0.28f, 0.39f, 0.46f),
        new Color(0.51f, 0.69f, 0.82f), new Color(0.62f, 0.56f, 0.28f),
        new Color(0.40f, 0.36f, 0.18f), new Color(0.31f, 0.44f, 0.54f),
        new Color(0.18f, 0.26f, 0.33f), new Color(0.80f, 0.84f, 0.64f),
        new Color(0.45f, 0.45f, 1.00f), new Color(0.26f, 0.24f, 0.72f),
        new Color(0.88f, 1.00f, 1.00f), new Color(0.86f, 0.65f, 0.24f),
        new Color(0.15f, 0.19f, 0.23f), new Color(0.88f, 0.94f, 0.43f),
        new Color(0.33f, 0.48f, 0.28f), new Color(0.10f, 0.12f, 0.14f),
    };

    static Material material;
    static Material outline;
    static readonly Dictionary<Mesh, Mesh> shells = new Dictionary<Mesh, Mesh>();

    public static void MakeAll()
    {
        System.IO.Directory.CreateDirectory(Folder);
        shells.Clear();

        material = LowPoly.Palette(Folder + "Img_Tower_Palette.png", Folder + "Mat_Towers.mat",
                                   Palette, Swatches, TemplateMaterial);
        outline = LowPoly.OutlineMaterial("Assets/Prefabs 2.0/Map Stuff/Decorations/Generated/Mat_Doodad_Outline.mat");

        // The projectiles first: the towers are pointed at them as they are built.
        BuildArrow();
        BuildOrb();

        BuildTowerBase();

        BuildBallista();
        BuildMystic();
        BuildFire();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>
    /// Puts the generated towers into the hand-built Level_01, which is both a level and the
    /// template every generated level is built from, so this is the only place the list has to
    /// change. Towers are looked up by the name on their Tower component, not by prefab name, so
    /// the swap is per tower: anything the generators have not replaced is left alone.
    /// Run with -executeMethod TowerMaker.SwapIntoLevelOne.
    /// </summary>
    public static void SwapIntoLevelOne()
    {
        const string Scene = "Assets/Scenes/Level_01.unity";
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);

        var game = Object.FindFirstObjectByType<GameManager>();
        if (game == null || game.Prefabs_Towers == null)
        {
            Debug.LogError("[TowerMaker] Level_01 has no GameManager with a tower list");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        var made = new Dictionary<string, GameObject>();
        foreach (var name in new[] { "Ballista", "Mystic", "Fire" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Folder + "Prefab_Tower_" + name + "_Gen.prefab");
            if (prefab != null)
                made[prefab.GetComponentInChildren<Tower>(true).name] = prefab;
        }

        int swapped = 0;
        for (int i = 0; i < game.Prefabs_Towers.Count; i++)
        {
            var standing = game.Prefabs_Towers[i];
            var tower = standing == null ? null : standing.GetComponentInChildren<Tower>(true);
            GameObject fresh;

            if (tower == null || !made.TryGetValue(tower.name, out fresh) || fresh == standing)
                continue;

            game.Prefabs_Towers[i] = fresh;
            swapped++;
            Debug.Log("[TowerMaker] " + tower.name + ": " + standing.name + " -> " + fresh.name);
        }

        EditorUtility.SetDirty(game);
        int rebuilt = SwapTheBases();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[TowerMaker] Level_01 now offers " + swapped + " generated towers of "
                  + game.Prefabs_Towers.Count + ", on " + rebuilt + " rebuilt bases");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    /// <summary>
    /// The ground a tower is built on. The 2018 base is a round stone pad with a tower silhouette
    /// stamped on it, turned to a random angle by <see cref="TowerBase"/> on the first frame - and
    /// it is the one thing in the scene that is neither a hexagon nor aligned to anything.
    ///
    /// This one is the tile's own hexagon, a little smaller, so it reads as ground that has been
    /// prepared rather than as a token dropped on the map. No icon: an empty cut-stone floor with
    /// six corner posts is already the only flat stone on a field of grass.
    ///
    /// The geometry starts at the prefab's own origin, where the 2018 one floats a tile's height
    /// above it, so the level builder places this one on the tile top like everything else.
    /// </summary>
    static void BuildTowerBase()
    {
        var root = new GameObject("Prefab_TowerBase_Gen");
        root.layer = LayerMask.NameToLayer("TowerBase");    // what the radial menu raycasts against
        root.AddComponent<SnapToHexGrid>();

        var pad = new LowPoly.Shape(Swatches);

        // Three courses: a dark footing cut into the ground, the body, and a pale capping.
        // No turn: with vertices at 0, 60, 120 degrees the hexagon's flats face the same six ways
        // the tile's do, so the base sits square inside the cell whichever one it is placed on.
        pad.Column(Vector3.zero, 1.16f, 1.16f, 0.10f, 6, StoneDark);
        pad.Column(Vector3.up * 0.10f, 1.10f, 1.06f, 0.30f, 6, Stone);
        pad.Column(Vector3.up * 0.40f, 1.12f, 1.12f, 0.08f, 6, StoneLight);
        pad.Disc(Vector3.up * 0.48f, 1.12f, 6, StoneLight);

        // A shallow socket in the middle, so the eye is told where the tower goes.
        pad.Column(Vector3.up * 0.44f, 0.74f, 0.74f, 0.04f, 6, StoneDark);
        pad.Disc(Vector3.up * 0.48f, 0.70f, 6, Stone);

        // Six posts on the corners. They are what stop it reading as a coin.
        for (int i = 0; i < 6; i++)
        {
            float angle = (i * 60f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.98f;
            pad.Column(at + Vector3.up * 0.48f, 0.13f, 0.11f, 0.16f, 5, Stone);
            pad.Disc(at + Vector3.up * 0.64f, 0.11f, 5, StoneLight);
        }

        // And moss where the stone meets the grass, which is the join that otherwise looks pasted.
        for (int i = 0; i < 6; i++)
        {
            float angle = (i * 60f + 30f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.92f;
            pad.Spike(at + Vector3.up * 0.48f, at + Vector3.up * 0.54f, 0.17f, 5, Moss);
        }

        Part("Platform", Save("Base_Pad", pad), root.transform, Vector3.zero);

        var spawn = new GameObject("TowerSpawnPoint");
        spawn.transform.SetParent(root.transform, false);
        spawn.transform.localPosition = Vector3.up * 0.50f;

        // Not a trigger: this is the box the build menu's raycast has to hit.
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.26f, 0f);
        box.size = new Vector3(2.0f, 0.56f, 2.0f);

        var towerBase = root.AddComponent<TowerBase>();
        towerBase.SpawnPointTransform = spawn.transform;

        Finish(root, "Prefab_TowerBase_Gen");
    }

    /// <summary>
    /// Replaces the hand-built level's tower bases with the generated one. Each keeps its cell,
    /// but rises a tile: the 2018 base's geometry floats a tile's height above its own origin and
    /// this one starts at it, so the stone ends up exactly where it was.
    /// </summary>
    static int SwapTheBases()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Prefab_TowerBase_Gen.prefab");
        if (prefab == null)
        {
            Debug.LogError("[TowerMaker] no generated tower base to swap in");
            return 0;
        }

        var grid = Object.FindFirstObjectByType<HexGrid>();
        var standing = Object.FindObjectsByType<TowerBase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int rebuilt = 0;

        foreach (var was in standing)
        {
            if (PrefabUtility.GetCorrespondingObjectFromSource(was.gameObject) == prefab)
                continue;       // already swapped: this runs again every time the towers are rebuilt

            var fresh = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            fresh.transform.SetParent(was.transform.parent, true);
            fresh.transform.position = was.transform.position + Vector3.up;
            fresh.transform.rotation = Quaternion.identity;

            foreach (var snap in fresh.GetComponentsInChildren<SnapToHexGrid>(true))
            {
                var serialized = new SerializedObject(snap);
                serialized.FindProperty("grid").objectReferenceValue = grid;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Object.DestroyImmediate(was.gameObject);
            rebuilt++;
        }

        return rebuilt;
    }

    // ---------------------------------------------------------------- Ballista

    /// <summary>
    /// A timber crossbow on a stone footing. Three things move: the turntable under it (turned by
    /// TowerStand), the bow itself (aimed by Ballista's LookAt, so it is modelled pointing along
    /// +Z, which is where LookAt sends it) and the string, which the Fire animation draws and looses.
    /// </summary>
    static void BuildBallista()
    {
        var root = new GameObject("Prefab_Tower_Ballista_Gen");
        root.AddComponent<SnapToHexGrid>();

        // The part that never moves: a stone footing with four timber legs leaning in.
        var legs = new LowPoly.Shape(Swatches);
        legs.Column(Vector3.zero, 0.84f, 0.76f, 0.18f, 6, Stone, 30f);
        legs.Disc(Vector3.up * 0.18f, 0.76f, 6, StoneLight, 30f);
        for (int i = 0; i < 4; i++)
        {
            float angle = (45f + i * 90f) * Mathf.Deg2Rad;
            var outAt = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            legs.Beam(outAt * 0.54f + Vector3.up * 0.14f, outAt * 0.23f + Vector3.up * 1.02f, 0.075f, Timber);
            // A brace between each pair, which is what keeps it from reading as a stool.
            float next = (45f + (i + 1) * 90f) * Mathf.Deg2Rad;
            var nextAt = new Vector3(Mathf.Cos(next), 0f, Mathf.Sin(next));
            legs.Beam(outAt * 0.40f + Vector3.up * 0.55f, nextAt * 0.40f + Vector3.up * 0.55f, 0.045f, TimberDark);
        }
        Part("Legs", Save("Ballista_Legs", legs), root.transform, Vector3.zero);

        // The turntable. TowerStand copies the bow's heading into this object, so everything that
        // should swing with the aim hangs off it.
        var standRotator = new GameObject("StandRotator");
        standRotator.transform.SetParent(root.transform, false);

        var table = new LowPoly.Shape(Swatches);
        table.Column(Vector3.zero, 0.46f, 0.44f, 0.15f, 8, Timber);
        table.Disc(Vector3.up * 0.15f, 0.44f, 8, Timber);
        table.Column(Vector3.up * 0.15f, 0.46f, 0.46f, 0.06f, 8, Iron);
        // Two cheeks for the bow to sit between.
        foreach (float side in new[] { -1f, 1f })
            table.Beam(new Vector3(side * 0.26f, 0.18f, -0.12f), new Vector3(side * 0.26f, 0.48f, 0.04f), 0.08f, Timber);
        Part("Rotator", Save("Ballista_Table", table), standRotator.transform, Vector3.up * 1.02f);

        var stand = new GameObject("Stand");
        stand.transform.SetParent(root.transform, false);
        var towerStand = stand.AddComponent<TowerStand>();
        towerStand.Rotator = standRotator;

        // The bow. This object is what Ballista.cs aims, so +Z is forward and the model is built
        // around that; the string is a separate child because the Fire clip slides it.
        var bow = new GameObject("Ballista");
        bow.transform.SetParent(root.transform, false);
        bow.transform.localPosition = new Vector3(0f, 1.46f, 0f);

        var stock = new LowPoly.Shape(Swatches);
        stock.Beam(new Vector3(0f, 0f, -0.62f), new Vector3(0f, 0f, 0.70f), 0.10f, Timber);
        // A trough along the top for the bolt to lie in.
        stock.Beam(new Vector3(0f, 0.11f, -0.42f), new Vector3(0f, 0.11f, 0.62f), 0.048f, TimberDark);
        // The two limbs, swept back, with iron caps at the tips.
        foreach (float side in new[] { -1f, 1f })
        {
            var tip = new Vector3(side * 0.74f, 0.03f, 0.16f);
            stock.Beam(new Vector3(side * 0.08f, 0.01f, 0.40f), tip, 0.07f, Timber);
            stock.Spike(tip, tip + new Vector3(side * 0.10f, 0f, -0.03f), 0.075f, 5, Iron);
        }
        // The winch at the back, and an iron collar where the stock meets the table.
        stock.Beam(new Vector3(-0.23f, 0.02f, -0.54f), new Vector3(0.23f, 0.02f, -0.54f), 0.10f, IronDark);
        stock.Column(new Vector3(0f, -0.13f, -0.02f), 0.14f, 0.12f, 0.14f, 6, Iron);
        Part("Bow", Save("Ballista_Bow", stock), bow.transform, Vector3.zero);

        // The string: a V from the two limb tips back to the nock. It is drawn as if the nock were
        // at the object's own origin, so sliding the object in Z draws and looses it.
        var cord = new LowPoly.Shape(Swatches);
        foreach (float side in new[] { -1f, 1f })
            cord.Beam(Vector3.zero, new Vector3(side * 0.74f, 0f, 0.16f) - new Vector3(0f, 0f, -0.34f), 0.015f, Cord);
        Part("String", Save("Ballista_String", cord), bow.transform, new Vector3(0f, 0.04f, -0.34f));

        var spawn = new GameObject("SpawnPoint");
        spawn.transform.SetParent(bow.transform, false);
        spawn.transform.localPosition = new Vector3(0f, 0.13f, 0.66f);

        var ballista = bow.AddComponent<Ballista>();
        var animator = bow.AddComponent<Animator>();
        animator.applyRootMotion = false;
        // Without this a tower off the edge of the view stops animating and comes back mid-shot.
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.runtimeAnimatorController = FiringAnimation();
        var range = bow.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = 0.5f;

        CopyTowerSettings(ballista, OldFolder + "Ballista Tower/Prefab_Tower_Ballista.prefab", spawn.transform);

        Finish(root, "Prefab_Tower_Ballista_Gen");
    }

    // ---------------------------------------------------------------- Mystic

    /// <summary>
    /// A stone dais with four crystals floating above it. The platform turns one way and the
    /// crystals orbit the other, both with the project's own Rotate_Y and Rotate_Y_FocalPoint,
    /// which is how the 2018 tower was meant to work - its crystals have the script but none of
    /// its axis flags set, so they have never actually spun.
    /// </summary>
    static void BuildMystic()
    {
        var root = new GameObject("Prefab_Tower_Mystic_Gen");
        root.AddComponent<SnapToHexGrid>();

        var bottom = new LowPoly.Shape(Swatches);
        bottom.Column(Vector3.zero, 0.90f, 0.82f, 0.24f, 6, Stone, 30f);
        bottom.Disc(Vector3.up * 0.24f, 0.82f, 6, StoneLight, 30f);
        bottom.Column(Vector3.up * 0.24f, 0.62f, 0.56f, 0.16f, 6, StoneDark, 30f);
        // Three struts leaning in, so the crystals have something to float above.
        for (int i = 0; i < 3; i++)
        {
            float angle = (i * 120f) * Mathf.Deg2Rad;
            var outAt = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            // Leaning out, not in: three struts meeting overhead made a stone cone and swallowed
            // the orb they are supposed to be holding up.
            bottom.Beam(outAt * 0.40f + Vector3.up * 0.34f, outAt * 0.56f + Vector3.up * 0.96f, 0.065f, Stone);
            bottom.Spike(outAt * 0.56f + Vector3.up * 0.96f, outAt * 0.56f + Vector3.up * 1.12f, 0.08f, 5, StoneLight);
        }
        Part("PlatformBottom", Save("Mystic_Base", bottom), root.transform, Vector3.zero);

        // The ring that turns: a slow counter-rotation under the orbit reads as machinery.
        var ring = new LowPoly.Shape(Swatches);
        ring.Column(Vector3.zero, 0.74f, 0.74f, 0.10f, 12, StoneDark);
        ring.Disc(Vector3.up * 0.10f, 0.74f, 12, Stone);
        for (int i = 0; i < 6; i++)
        {
            float angle = (i * 60f) * Mathf.Deg2Rad;
            var outAt = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            ring.Spike(outAt * 0.72f + Vector3.up * 0.10f, outAt * 0.94f + Vector3.up * 0.18f, 0.07f, 4, StoneLight);
        }
        var platform = Part("PlatformMain", Save("Mystic_Ring", ring), root.transform, Vector3.up * 0.38f);
        var spin = platform.AddComponent<Rotate_Y>();
        spin.Y = true;
        spin.clockwise = false;
        spin.speed = 18f;

        // The orb the crystals answer to, and what the tower fires from.
        var orb = new LowPoly.Shape(Swatches);
        orb.Spike(Vector3.zero, Vector3.up * 0.44f, 0.30f, 6, Crystal);
        orb.Spike(Vector3.zero, Vector3.down * 0.44f, 0.30f, 6, CrystalDark);
        orb.Spike(Vector3.up * 0.04f, Vector3.up * 0.20f, 0.13f, 6, Glow);
        var focal = Part("FocalPoint", Save("Mystic_Orb", orb), root.transform, Vector3.up * 1.62f);
        var orbSpin = focal.AddComponent<Rotate_Y>();
        orbSpin.Y = true;
        orbSpin.speed = 42f;
        focal.AddComponent<Hover>().height = 0.09f;

        // Four shards, orbiting the orb and turning as they go.
        var shard = new LowPoly.Shape(Swatches);
        shard.Spike(Vector3.zero, Vector3.up * 0.40f, 0.14f, 5, Crystal);
        shard.Spike(Vector3.zero, Vector3.down * 0.24f, 0.14f, 5, CrystalDark);
        var shardMesh = Save("Mystic_Shard", shard);

        for (int i = 0; i < 4; i++)
        {
            float angle = (i * 90f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(angle) * 0.74f, 1.52f, Mathf.Sin(angle) * 0.74f);
            var crystal = Part("Crystal" + (i + 1), shardMesh, root.transform, at);

            var orbit = crystal.AddComponent<Rotate_Y_FocalPoint>();
            orbit.FocalPoint = focal.transform;
            orbit.speed = 36f;

            var turn = crystal.AddComponent<Rotate_Y>();
            turn.Y = true;
            turn.speed = 90f;

            var bob = crystal.AddComponent<Hover>();
            bob.height = 0.11f;
            bob.rate = 0.42f;
        }

        var mystic = root.AddComponent<Mystic>();
        var range = root.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = 0.5f;

        CopyTowerSettings(mystic, OldFolder + "Mystic Tower/Prefab_Tower_Mystic.prefab", focal.transform);

        Finish(root, "Prefab_Tower_Mystic_Gen");
    }

    // ---------------------------------------------------------------- Fire

    /// <summary>
    /// A brazier. It has no projectile - it burns everything in reach - so what has to move is the
    /// fire itself, and the 2018 particle systems are carried over whole rather than remade: they
    /// are already the right kind of stylised, and FireTower turns their emission on and off.
    /// </summary>
    static void BuildFire()
    {
        var root = new GameObject("Prefab_Tower_Fire_Gen");
        root.AddComponent<SnapToHexGrid>();

        var stand = new LowPoly.Shape(Swatches);
        stand.Column(Vector3.zero, 0.88f, 0.78f, 0.24f, 6, Stone, 30f);
        stand.Disc(Vector3.up * 0.24f, 0.78f, 6, StoneLight, 30f);
        stand.Column(Vector3.up * 0.24f, 0.44f, 0.36f, 0.78f, 6, StoneDark, 30f);
        Part("Bottom", Save("Fire_Stand", stand), root.transform, Vector3.zero);

        var bowl = new LowPoly.Shape(Swatches);
        bowl.Column(Vector3.zero, 0.38f, 0.72f, 0.42f, 8, Stone);         // the flare of the bowl
        bowl.Column(Vector3.up * 0.42f, 0.73f, 0.73f, 0.09f, 8, StoneLight);
        bowl.Disc(Vector3.up * 0.38f, 0.64f, 8, Coal);                    // what is left of the fuel
        for (int i = 0; i < 5; i++)
        {
            float angle = (i * 72f + 18f) * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Cos(angle) * 0.30f, 0.38f, Mathf.Sin(angle) * 0.30f);
            bowl.Spike(at, at + Vector3.up * 0.16f, 0.11f, 5, i % 2 == 0 ? Ember : Coal);
        }
        Part("Top", Save("Fire_Bowl", bowl), root.transform, Vector3.up * 1.02f);

        // The flames, in the same flat-shaded cones as everything else. Three of them, each on its
        // own clock, so the fire does not pulse as one lump; FlameFlicker moves them and puts them
        // out when nothing is in range.
        var flame = new LowPoly.Shape(Swatches);
        flame.Spike(Vector3.zero, Vector3.up * 0.86f, 0.30f, 6, Ember);
        flame.Spike(Vector3.up * 0.06f, Vector3.up * 0.60f, 0.18f, 6, Brass);
        var flameMesh = Save("Fire_Flame", flame);

        // Above the rim, not down in the bowl: at 1.34 the stone hid all but the tips.
        var fires = new[]
        {
            new Vector3(0f, 1.46f, 0f),
            new Vector3(0.22f, 1.40f, 0.13f),
            new Vector3(-0.18f, 1.42f, -0.17f),
        };
        var sizes = new[] { 1.25f, 0.70f, 0.60f };

        for (int i = 0; i < fires.Length; i++)
        {
            var lick = Part("Flame" + (i + 1), flameMesh, root.transform, fires[i]);
            lick.transform.localScale = Vector3.one * sizes[i];
            var flicker = lick.AddComponent<FlameFlicker>();
            flicker.rate = 3.4f - i * 0.55f;
            flicker.spin = 55f + i * 24f;
        }

        var fire = root.AddComponent<FireTower>();
        var range = root.AddComponent<SphereCollider>();
        range.isTrigger = true;
        range.radius = 0.5f;

        CopyTowerSettings(fire, OldFolder + "Fire Tower/PREFAB Tower_Fire.prefab", null);

        Finish(root, "Prefab_Tower_Fire_Gen");
    }

    /// <summary>
    /// Writes the Ballista's two clips and the controller that plays them, so no part of this is
    /// hand-authored in the editor.
    ///
    /// <see cref="Ballista"/> calls anim.Play("Fire") and, separately, refuses to reload while
    /// anim.GetCurrentAnimatorStateInfo(0).IsName("Fire"). So there have to be exactly two states,
    /// the firing one has to be called "Fire", and it has to leave by itself when the clip ends -
    /// a Fire state with no way out would hold the tower at one shot forever.
    /// </summary>
    static RuntimeAnimatorController FiringAnimation()
    {
        // Where the string sits when the bow is spanned, and where it stops when it is loosed.
        const float Drawn = -0.34f;
        const float Loosed = -0.02f;

        var idle = new AnimationClip { name = "Idle", frameRate = 60f };
        idle.SetCurve("String", typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, 1f, Drawn));
        idle.SetCurve("Bow", typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, 1f, 0f));
        Write(idle, "Anim_Ballista_Idle");

        var fire = new AnimationClip { name = "Fire", frameRate = 60f };

        // The string goes first and fast, overshoots a little, then is winched back.
        fire.SetCurve("String", typeof(Transform), "m_LocalPosition.z", new AnimationCurve(
            new Keyframe(0f, Drawn),
            new Keyframe(0.05f, Loosed),
            new Keyframe(0.11f, Loosed - 0.03f),
            new Keyframe(0.55f, Drawn)));

        // And the whole bow kicks back against its own stand.
        fire.SetCurve("Bow", typeof(Transform), "m_LocalPosition.z", new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.05f, -0.12f),
            new Keyframe(0.30f, 0f)));
        Write(fire, "Anim_Ballista_Fire");

        string path = Folder + "Ballista.controller";
        AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;

        var waiting = machine.AddState("Idle");
        waiting.motion = idle;
        machine.defaultState = waiting;

        var shooting = machine.AddState("Fire");
        shooting.motion = fire;

        var back = shooting.AddTransition(waiting);
        back.hasExitTime = true;
        back.exitTime = 1f;
        back.duration = 0f;

        return controller;
    }

    static void Write(AnimationClip clip, string name)
    {
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = clip.name == "Idle";
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = Folder + name + ".anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
    }

    // ---------------------------------------------------------------- projectiles

    /// <summary>
    /// The Ballista's bolt. <see cref="Arrow"/> does transform.LookAt every FixedUpdate, so the
    /// shaft is modelled along +Z and the root's own rotation is not ours to use; and it owns
    /// transform.localScale, which it shrinks and restores on impact. That leaves the child: the
    /// shaft spins about the flight axis, which is what fletching is for.
    /// </summary>
    static void BuildArrow()
    {
        var root = new GameObject("Prefab_Projectile_Arrow_Gen");

        var bolt = new LowPoly.Shape(Swatches);
        bolt.Beam(new Vector3(0f, 0f, -0.26f), new Vector3(0f, 0f, 0.17f), 0.022f, Timber);
        bolt.Spike(new Vector3(0f, 0f, 0.15f), new Vector3(0f, 0f, 0.36f), 0.05f, 4, Iron);
        bolt.Column(new Vector3(0f, 0f, 0.10f), 0.032f, 0.032f, 0.04f, 6, Brass);

        // Three fins at the back, each a flat blade drawn on both sides so it does not vanish
        // from one half of its own spin.
        for (int i = 0; i < 3; i++)
        {
            float angle = (i * 120f) * Mathf.Deg2Rad;
            var outAt = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.075f;
            var back = new Vector3(0f, 0f, -0.27f);
            var front = new Vector3(0f, 0f, -0.12f);

            bolt.Quad(back, back + outAt, front + outAt * 0.55f, front, Cord);
            bolt.Quad(front, front + outAt * 0.55f, back + outAt, back, Cord);
        }

        var shaft = Part("Shaft", Save("Arrow", bolt), root.transform, Vector3.zero);
        var spin = shaft.AddComponent<Rotate_Y>();
        spin.Z = true;              // about the flight axis, which is the child's local Z
        spin.speed = 220f;

        var hit = root.AddComponent<SphereCollider>();
        hit.isTrigger = true;
        hit.radius = 0.13f;

        var arrow = root.AddComponent<Arrow>();
        CopyProjectileSettings(arrow, "Assets/Prefabs 2.0/Projectiles/Arrow/Prefab_Projectile_Arrow.prefab");

        var was = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs 2.0/Projectiles/Arrow/Prefab_Projectile_Arrow.prefab");
        var old = was == null ? null : was.GetComponent<Arrow>();
        if (old != null)
            arrow.SelfDestructDuration = old.SelfDestructDuration;

        Finish(root, "Prefab_Projectile_Arrow_Gen");
    }

    /// <summary>
    /// The Mystic's orb. <see cref="DarkMatter"/> grows and shrinks the root as it spawns and
    /// detonates, and reddens a child it calls Core by name, so the Core here is a real renderer
    /// for it to find; the shards around it are a separate child, left free to turn.
    /// </summary>
    static void BuildOrb()
    {
        var root = new GameObject("Prefab_Projectile_DarkMatter_Gen");

        // The core, which the script tints towards red as the orb goes off.
        var middle = new LowPoly.Shape(Swatches);
        middle.Spike(Vector3.zero, Vector3.up * 0.15f, 0.11f, 6, Glow);
        middle.Spike(Vector3.zero, Vector3.down * 0.15f, 0.11f, 6, Glow);
        var core = Part("Core", Save("Orb_Core", middle), root.transform, Vector3.zero);

        // And the shell of shards around it, tumbling.
        var shell = new LowPoly.Shape(Swatches);
        for (int i = 0; i < 4; i++)
        {
            float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
            var outAt = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.17f;
            shell.Spike(outAt, outAt + Vector3.up * 0.13f, 0.06f, 4, Crystal);
            shell.Spike(outAt, outAt + Vector3.down * 0.13f, 0.06f, 4, CrystalDark);
        }
        var shards = Part("Shell", Save("Orb_Shell", shell), root.transform, Vector3.zero);

        var tumble = shards.AddComponent<Rotate_Y>();
        tumble.Y = true;
        tumble.X = true;
        tumble.speed = 150f;

        var hit = root.AddComponent<SphereCollider>();
        hit.isTrigger = true;
        hit.radius = 0.16f;

        var orb = root.AddComponent<DarkMatter>();
        orb.Core = core;
        CopyProjectileSettings(orb, "Assets/Prefabs 2.0/Projectiles/Dark Matter/Prefab_Projectile_DarkMatter.prefab");

        var was = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs 2.0/Projectiles/Dark Matter/Prefab_Projectile_DarkMatter.prefab");
        var old = was == null ? null : was.GetComponent<DarkMatter>();
        if (old != null)
        {
            orb.VelocityMultiplier = old.VelocityMultiplier;
            orb.SpawnGrowthSpeed = old.SpawnGrowthSpeed;
            orb.DetonateTimer = old.DetonateTimer;
            orb.DetonateGrowthSpeed = old.DetonateGrowthSpeed;
            orb.DetonateRange = old.DetonateRange;
            orb.DetonateDmgMultiplier = old.DetonateDmgMultiplier;
        }

        Finish(root, "Prefab_Projectile_DarkMatter_Gen");
    }

    /// <summary>
    /// Keeps the old projectile's numbers. Damage is taken from the firing tower at load time, but
    /// speed and reach are the prefab's own, and a slower arrow is a different game.
    /// </summary>
    static void CopyProjectileSettings(Projectile fresh, string oldPath)
    {
        var old = AssetDatabase.LoadAssetAtPath<GameObject>(oldPath);
        var was = old == null ? null : old.GetComponent<Projectile>();
        if (was == null)
        {
            Debug.LogError("[TowerMaker] no projectile to copy settings from at " + oldPath);
            return;
        }

        fresh.AttackPower = was.AttackPower;
        fresh.Velocity = was.Velocity;
        fresh.Range = was.Range;
    }

    // ---------------------------------------------------------------- shared

    /// <summary>
    /// Copies what the old prefab's Tower was set to - which tower it is, its fallback stats and
    /// which projectile it fires - so the new one is a swap and not a rebalance. The live stats
    /// come from Resources/Balance/towers.json at runtime; these only matter if the catalog has
    /// nothing to say about this tower.
    /// </summary>
    static void CopyTowerSettings(Tower fresh, string oldPath, Transform spawn)
    {
        var old = AssetDatabase.LoadAssetAtPath<GameObject>(oldPath);
        var was = old == null ? null : old.GetComponentInChildren<Tower>(true);
        if (was == null)
        {
            Debug.LogError("[TowerMaker] no tower to copy settings from at " + oldPath);
            return;
        }

        fresh.name = was.name;
        fresh.AttackPower = was.AttackPower;
        fresh.AttackSpeed = was.AttackSpeed;
        fresh.Range = was.Range;
        // Not the old projectile: the generated one, by the name the old one leads to.
        var generated = AssetDatabase.LoadAssetAtPath<GameObject>(
            was.ProjectilePrefab == null ? "" : Folder + was.ProjectilePrefab.name + "_Gen.prefab");
        fresh.ProjectilePrefab = generated != null ? generated : was.ProjectilePrefab;
        if (was.ProjectilePrefab != null && generated == null)
            Debug.LogWarning("[TowerMaker] " + fresh.name + " still fires the 2018 "
                             + was.ProjectilePrefab.name + ": no generated one was found");
        fresh.ProjectileSpawnPoint = spawn;
    }

    /// <summary>Saves a part's mesh, with its outline shell inside the same asset.</summary>
    static Mesh Save(string name, LowPoly.Shape shape)
    {
        var mesh = shape.ToMesh("Mesh_Tower_" + name);
        string path = Folder + "Mesh_Tower_" + name + ".asset";

        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        var shell = LowPoly.Shell(mesh, "Mesh_Tower_" + name, OutlineWidth);
        AssetDatabase.AddObjectToAsset(shell, mesh);
        shells[mesh] = shell;
        return mesh;
    }

    /// <summary>One visible piece: its mesh, and the black shell that outlines it.</summary>
    static GameObject Part(string name, Mesh mesh, Transform parent, Vector3 at)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;

        var hull = new GameObject("Outline");
        hull.transform.SetParent(go.transform, false);
        hull.AddComponent<MeshFilter>().sharedMesh = shells[mesh];
        hull.AddComponent<MeshRenderer>().sharedMaterial = outline;

        return go;
    }

    static void Finish(GameObject root, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(root, Folder + name + ".prefab");

        int vertices = 0;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            if (filter.sharedMesh != null && !filter.name.StartsWith("Outline"))
                vertices += filter.sharedMesh.vertexCount;

        var bounds = new Bounds(root.transform.position, Vector3.zero);
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            bounds.Encapsulate(renderer.bounds);

        Object.DestroyImmediate(root);

        Debug.Log("[TowerMaker] " + name + ": " + vertices + " vertices, "
                  + bounds.size.x.ToString("0.00") + " across, " + bounds.size.y.ToString("0.00") + " tall");
    }
}
