using LowPolyArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds a castle shaped like the ground it stands on: a hexagonal keep inside a hexagonal
/// curtain wall, sized to one map tile, with its gate on a flat face.
///
/// The 2018 castle is a square building that covers 8.2 by 8.2 - its own hex and all six
/// neighbours - so a layout cannot put a tower base anywhere near it, which is exactly where a
/// level wants its last line of defence. A hex castle fits its own tile and leaves them free.
///
/// It also lines up with the grid by construction. The six directions a road can arrive from are
/// the six faces of a hex, so a hexagonal wall with the gate on a face meets every road square on.
/// The gate is the model's own -X, which is where the 2018 castle keeps its door, so the level
/// builder turns this one with the same rule.
///
/// Run with -executeMethod CastleMaker.Make, or tools/make-castle.sh.
/// </summary>
public static class CastleMaker
{
    const string Folder = "Assets/Prefabs 2.0/Map Stuff/Decorations/Generated/";
    const string TemplateMaterial = "Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Mat_Forest.mat";
    const int Swatches = 4;
    const float OutlineWidth = 0.025f;

    // The tile is 2.598 across its flats, so anything inside a hex of this corner radius sits on
    // its own cell with a little daylight around it.
    const float Ground = 1.33f;

    const int Stone = 0, StoneDark = 1, StoneLight = 2, Roof = 3;
    const int Timber = 4, TimberDark = 5, Flag = 6, Gold = 7;

    // Mixed cold on purpose. The level's directional light is warm enough that it passes a flat
    // grey through at roughly 1 : 0.75 : 0.72, so a grey texture comes out pink; measured against
    // the 2018 castle, which renders at a cool (91, 93, 108), these are the colours that land
    // where it does. The doodad palette is bent the same way for the same reason.
    static readonly Color[] Palette =
    {
        new Color(0.40f, 0.55f, 0.66f), new Color(0.28f, 0.39f, 0.46f),
        new Color(0.51f, 0.69f, 0.82f), new Color(0.20f, 0.28f, 0.35f),
        new Color(0.48f, 0.44f, 0.21f), new Color(0.30f, 0.27f, 0.13f),
        new Color(0.80f, 0.22f, 0.22f), new Color(0.78f, 0.72f, 0.34f),
        new Color(0.40f, 0.55f, 0.66f), new Color(0.28f, 0.39f, 0.46f),
        new Color(0.51f, 0.69f, 0.82f), new Color(0.20f, 0.28f, 0.35f),
        new Color(0.48f, 0.44f, 0.21f), new Color(0.30f, 0.27f, 0.13f),
        new Color(0.80f, 0.22f, 0.22f), new Color(0.78f, 0.72f, 0.34f),
    };

    /// <summary>
    /// The face the gate sits on: the one whose outward normal is -X, where the 2018 castle keeps
    /// its door, so the level builder turns this castle with the rule it already has.
    ///
    /// Corner k of the hexagon is at 30 + 60k degrees and face k spans corners k and k+1, so face
    /// k looks along 60 + 60k: face 2 looks along 180, which is -X. That also settles the rest of
    /// the shape. A road arrives from one of the six neighbouring cells, which on this grid lie at
    /// 30, 90, 150, 210, 270 and 330 degrees, and the builder turns the castle until -X looks that
    /// way; every other face turns with it, landing on 30 + 60k as well. So the castle's faces come
    /// to rest on the tile's faces and its corners on the tile's corners, whichever way it faces.
    /// </summary>
    const int GateFace = 2;

    public static void Make()
    {
        System.IO.Directory.CreateDirectory(Folder);

        var shape = new LowPoly.Shape(Swatches);
        Build(shape);

        var mesh = shape.ToMesh("Mesh_Castle");
        string meshPath = Folder + "Mesh_Castle.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var shell = LowPoly.Shell(mesh, "Mesh_Castle", OutlineWidth);
        AssetDatabase.AddObjectToAsset(shell, mesh);

        var material = LowPoly.Palette(Folder + "Img_Castle_Palette.png", Folder + "Mat_Castle.mat",
                                       Palette, Swatches, TemplateMaterial);
        var outline = LowPoly.OutlineMaterial(Folder + "Mat_Doodad_Outline.mat");

        var castle = new GameObject("Prefab_Castle_Hex");
        castle.tag = "PlayerBase";
        castle.AddComponent<MeshFilter>().sharedMesh = mesh;
        castle.AddComponent<MeshRenderer>().sharedMaterial = material;
        castle.AddComponent<SnapToHexGrid>();
        castle.AddComponent<PlayerBase>().maxHealth = 10;

        // A box the size of the building, so a click lands on the castle and not through it.
        // The 2018 one carries a 12 by 8 by 12 box, which is most of the reason it swallows
        // everything around it.
        var box = castle.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 2.4f, 0f);
        box.size = new Vector3(2.4f, 4.8f, 2.4f);

        var hull = new GameObject("Outline");
        hull.transform.SetParent(castle.transform, false);
        hull.AddComponent<MeshFilter>().sharedMesh = shell;
        hull.AddComponent<MeshRenderer>().sharedMaterial = outline;

        PrefabUtility.SaveAsPrefabAsset(castle, Folder + "Prefab_Castle_Hex.prefab");
        Object.DestroyImmediate(castle);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CastleMaker] built a hex castle: " + mesh.vertexCount + " vertices, "
                  + mesh.bounds.size.x.ToString("0.00") + " across, " + mesh.bounds.size.y.ToString("0.00") + " tall");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    // The storeys, from the ground up. The 2018 castle is 8 tall and 8 wide; this one has to hold
    // the same corner of the map while standing on one tile, so it buys its presence in height.
    const float SkirtTop = 0.30f;    // the apron the whole thing stands on
    const float WallTop = 1.45f;     // the walk along the curtain wall
    const float Outer = 1.30f;
    const float Inner = 1.05f;

    /// <summary>
    /// Puts the keep into the hand-built Level_01, where the 2018 castle stood. Generated levels
    /// get it from the level builder; this is the one scene the builder does not write.
    /// Run with -executeMethod CastleMaker.SwapIntoLevelOne.
    /// </summary>
    public static void SwapIntoLevelOne()
    {
        const string Scene = "Assets/Scenes/Level_01.unity";
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);

        var old = Object.FindFirstObjectByType<PlayerBase>();
        if (old == null)
        {
            Debug.LogError("[CastleMaker] Level_01 has no castle");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Prefab_Castle_Hex.prefab");
        var castle = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        castle.name = old.name;
        castle.transform.SetParent(old.transform.parent, true);

        // The same cell and the same facing - both castles keep their gate on local -X - but the
        // 2018 castle's pivot sits half a tile low, where this one stands on the tile's top.
        var stood = old.transform.position;
        castle.transform.position = new Vector3(stood.x, 1f, stood.z);
        castle.transform.rotation = old.transform.rotation;

        castle.GetComponent<PlayerBase>().maxHealth = old.maxHealth;

        var unitPath = Object.FindFirstObjectByType<UnitPath>();
        if (unitPath != null)
            unitPath.PlayerBase = castle.GetComponent<PlayerBase>();

        var grid = Object.FindFirstObjectByType<HexGrid>();
        foreach (var snap in castle.GetComponentsInChildren<SnapToHexGrid>(true))
        {
            var serialized = new SerializedObject(snap);
            serialized.FindProperty("grid").objectReferenceValue = grid;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        Object.DestroyImmediate(old.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[CastleMaker] Level_01 now stands on the keep, at "
                  + castle.transform.position.ToString("0.00"));

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    static void Build(LowPoly.Shape shape)
    {
        // A skirt at the foot, stepped twice. It reads as the rock the castle was built on and
        // gives the walls something to rise out of; without it the walls end in mid-air.
        Prism(shape, Ground + 0.13f, 0f, 0.16f, StoneDark);
        Prism(shape, Ground + 0.05f, 0.16f, 0.08f, StoneDark);
        Prism(shape, Ground - 0.04f, 0.24f, 0.06f, Stone);

        for (int face = 0; face < 6; face++)
        {
            if (face == GateFace)
                Gatehouse(shape, face, Inner, Outer, WallTop);
            else
            {
                Wall(shape, face, Inner, Outer, SkirtTop, WallTop, Stone);
                Merlons(shape, face, Inner, Outer, WallTop);
                ArrowSlit(shape, face, Outer, 0.95f);
            }
        }

        // A turret on every corner, which is what makes the hexagon read as a castle and not a pot.
        for (int corner = 0; corner < 6; corner++)
        {
            // Out on the corner, so each turret stands proud of the two wall faces that meet
            // there, but not so far out that it leans over the next cell: the tile's own corners
            // are 1.5 from the middle, and this reaches 1.49.
            var at = Corner(Outer - 0.09f, corner);
            float height = corner == GateFace || corner == (GateFace + 1) % 6 ? 2.45f : 1.95f;
            shape.Column(at + Vector3.up * SkirtTop, 0.28f, 0.25f, height, 6, Stone, 30f);
            shape.Disc(at + Vector3.up * (SkirtTop + height), 0.25f, 6, StoneLight, 30f);
            Crown(shape, at + Vector3.up * (SkirtTop + height), 0.25f, 0.17f, 6);

            // A ring of corbels under each turret's top, which is what stops a tall tower reading
            // as a pipe.
            shape.Column(at + Vector3.up * (SkirtTop + height - 0.16f), 0.26f, 0.30f, 0.16f, 6, StoneLight, 30f);
        }

        Keep(shape);
    }

    /// <summary>A dark slit in a wall face: a window with no glass to model.</summary>
    static void ArrowSlit(LowPoly.Shape shape, int face, float outer, float at)
    {
        var outward = FaceNormal(face);
        var across = Vector3.Cross(Vector3.up, outward) * 0.05f;
        var middle = outward * (outer * 0.867f + 0.01f) + Vector3.up * at;
        shape.Quad(middle - across, middle - across + Vector3.up * 0.34f,
                   middle + across + Vector3.up * 0.34f, middle + across, Roof);
    }

    /// <summary>
    /// The tower in the middle: three storeys, each set back from the one below, with a window
    /// over the gate on every floor and the flag on top. This is what carries the castle at map
    /// zoom - the walls are too low to be seen from across a level, but the keep is not.
    /// </summary>
    static void Keep(LowPoly.Shape shape)
    {
        const float Radius = 0.79f;
        var foot = Vector3.up * (SkirtTop - 0.06f);
        var outward = FaceNormal(GateFace);

        // A plinth, then the main shaft, then a storey set back from it.
        shape.Column(foot, Radius + 0.05f, Radius + 0.05f, 0.18f, 6, StoneDark, 30f);

        const float ShaftTop = 3.05f;
        shape.Column(foot, Radius, Radius * 0.95f, ShaftTop, 6, Stone, 30f);

        // Pilasters up the shaft, on the three faces that are seen from the usual camera. Flat
        // stone over three metres reads as a chimney; these break it up.
        for (int face = 0; face < 6; face += 2)
            Pilaster(shape, face, Radius, foot.y + 0.1f, foot.y + ShaftTop);

        var ledge = foot + Vector3.up * ShaftTop;
        shape.Column(ledge, Radius * 0.95f, Radius + 0.06f, 0.18f, 6, StoneLight, 30f);   // corbels
        shape.Disc(ledge + Vector3.up * 0.18f, Radius + 0.06f, 6, Stone, 30f);

        const float UpperTop = 1.15f;
        var upper = ledge + Vector3.up * 0.18f;
        shape.Column(upper, Radius * 0.72f, Radius * 0.68f, UpperTop, 6, Stone, 30f);
        shape.Disc(upper + Vector3.up * UpperTop, Radius * 0.68f, 6, Roof, 30f);
        Crown(shape, upper + Vector3.up * UpperTop, Radius * 0.68f, 0.26f, 6);

        // Windows over the gate, one to a storey, so the eye can count the floors.
        Window(shape, outward, foot + Vector3.up * 0.95f, Radius, 0.40f);
        Window(shape, outward, foot + Vector3.up * 2.05f, Radius, 0.40f);
        Window(shape, outward, upper + Vector3.up * 0.42f, Radius * 0.72f, 0.34f);

        var top = upper + Vector3.up * (UpperTop + 0.26f);
        shape.Column(top, 0.04f, 0.035f, 1.25f, 4, TimberDark);

        var pole = top + Vector3.up * 1.23f;
        var wave = Vector3.Cross(Vector3.up, outward);
        shape.Quad(pole, pole - Vector3.up * 0.34f,
                   pole - Vector3.up * 0.38f + wave * 0.60f, pole - Vector3.up * 0.04f + wave * 0.60f, Flag);
        shape.Quad(pole - Vector3.up * 0.04f + wave * 0.60f, pole - Vector3.up * 0.38f + wave * 0.60f,
                   pole - Vector3.up * 0.34f, pole, Flag);
    }

    /// <summary>A shallow rib running up a face of the keep.</summary>
    static void Pilaster(LowPoly.Shape shape, int face, float radius, float bottom, float top)
    {
        var outward = FaceNormal(face);
        var across = Vector3.Cross(Vector3.up, outward) * 0.14f;
        var at = outward * (radius * 0.867f);
        var out2 = outward * 0.06f;

        Box(shape, at - across, at + across, at + across + out2, at - across + out2, bottom, top, Stone);
    }

    /// <summary>A window with a sill, set on the face the road arrives at.</summary>
    static void Window(LowPoly.Shape shape, Vector3 outward, Vector3 at, float radius, float height)
    {
        var across = Vector3.Cross(Vector3.up, outward) * 0.105f;
        var sill = at + outward * (radius * 0.867f + 0.012f);

        shape.Quad(sill - across, sill - across + Vector3.up * height,
                   sill + across + Vector3.up * height, sill + across, StoneDark);
        Box(shape, sill - across * 1.6f + outward * 0.05f, sill + across * 1.6f + outward * 0.05f,
            sill + across * 1.6f, sill - across * 1.6f, -0.08f, 0f, StoneLight);
    }

    /// <summary>One straight run of curtain wall, between two corners of the hexagon.</summary>
    static void Wall(LowPoly.Shape shape, int face, float inner, float outer, float bottom, float top, int swatch)
    {
        var o1 = Corner(outer, face);
        var o2 = Corner(outer, face + 1);
        var i1 = Corner(inner, face);
        var i2 = Corner(inner, face + 1);

        Box(shape, o1, o2, i2, i1, bottom, top, swatch);
    }

    /// <summary>The teeth along the top of a wall.</summary>
    static void Merlons(LowPoly.Shape shape, int face, float inner, float outer, float top)
    {
        var o1 = Corner(outer, face);
        var o2 = Corner(outer, face + 1);
        var i1 = Corner(inner, face);
        var i2 = Corner(inner, face + 1);

        const int Teeth = 3;
        for (int tooth = 0; tooth < Teeth; tooth++)
        {
            float from = (tooth + 0.18f) / Teeth;
            float to = (tooth + 0.82f) / Teeth;
            Box(shape, Vector3.Lerp(o1, o2, from), Vector3.Lerp(o1, o2, to),
                       Vector3.Lerp(i1, i2, to), Vector3.Lerp(i1, i2, from), top, top + 0.18f, StoneLight);
        }
    }

    /// <summary>The face the road arrives at: two piers, a lintel over them, and a timber door.</summary>
    static void Gatehouse(LowPoly.Shape shape, int face, float inner, float outer, float top)
    {
        var o1 = Corner(outer, face);
        var o2 = Corner(outer, face + 1);
        var i1 = Corner(inner, face);
        var i2 = Corner(inner, face + 1);

        const float Opening = 0.33f;    // how much of the face the doorway takes, each side of centre
        float left = 0.5f - Opening, right = 0.5f + Opening;
        const float Head = 1.15f;       // how high the doorway reaches

        Box(shape, o1, Vector3.Lerp(o1, o2, left), Vector3.Lerp(i1, i2, left), i1, SkirtTop, top + 0.42f, Stone);
        Box(shape, Vector3.Lerp(o1, o2, right), o2, i2, Vector3.Lerp(i1, i2, right), SkirtTop, top + 0.42f, Stone);

        // The wall carries straight on over the doorway, with one pale band of stone for the arch
        // so the opening has an edge instead of just stopping.
        Box(shape, Vector3.Lerp(o1, o2, left), Vector3.Lerp(o1, o2, right),
                   Vector3.Lerp(i1, i2, right), Vector3.Lerp(i1, i2, left), Head + 0.08f, top + 0.42f, Stone);
        Box(shape, Vector3.Lerp(o1, o2, left), Vector3.Lerp(o1, o2, right),
                   Vector3.Lerp(i1, i2, right), Vector3.Lerp(i1, i2, left), Head, Head + 0.08f, StoneLight);

        // The door itself, set a little inside the arch so the stone frames it.
        var d1 = Vector3.Lerp(o1, o2, left + 0.07f);
        var d2 = Vector3.Lerp(o1, o2, right - 0.07f);
        var inward = FaceNormal(face) * -0.14f;
        Box(shape, d1 + inward, d2 + inward,
            Vector3.Lerp(i1, i2, right - 0.07f), Vector3.Lerp(i1, i2, left + 0.07f), SkirtTop, Head, Timber);

        // Two bands of iron across the door.
        for (int band = 0; band < 2; band++)
        {
            float y = 0.54f + band * 0.32f;
            var a = d1 + inward * 1.6f + Vector3.up * y;
            var b = d2 + inward * 1.6f + Vector3.up * y;
            shape.Quad(a, a + Vector3.up * 0.08f, b + Vector3.up * 0.08f, b, TimberDark);
        }
    }

    /// <summary>Teeth around the top of a round tower.</summary>
    static void Crown(LowPoly.Shape shape, Vector3 at, float radius, float height, int sides)
    {
        for (int i = 0; i < sides; i++)
        {
            var a = at + Ring(i + 0.18f, sides, radius);
            var b = at + Ring(i + 0.82f, sides, radius);
            var ai = at + Ring(i + 0.18f, sides, radius - 0.1f);
            var bi = at + Ring(i + 0.82f, sides, radius - 0.1f);
            Box(shape, a, b, bi, ai, 0f, height, StoneLight);
        }
    }

    /// <summary>A hexagonal slab: the courtyard floor and its lip.</summary>
    static void Prism(LowPoly.Shape shape, float radius, float bottom, float height, int swatch)
    {
        shape.Column(Vector3.up * bottom, radius, radius, height, 6, swatch, 30f);
        shape.Disc(Vector3.up * (bottom + height), radius, 6, swatch, 30f);
    }

    /// <summary>A block standing on four corners, from one height to another.</summary>
    static void Box(LowPoly.Shape shape, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float bottom, float top, int swatch)
    {
        Vector3 up = Vector3.up * top, down = Vector3.up * bottom;
        Vector3 a0 = a + down, b0 = b + down, c0 = c + down, d0 = d + down;
        Vector3 a1 = a + up, b1 = b + up, c1 = c + up, d1 = d + up;

        shape.Quad(a0, a1, b1, b0, swatch);
        shape.Quad(b0, b1, c1, c0, swatch);
        shape.Quad(c0, c1, d1, d0, swatch);
        shape.Quad(d0, d1, a1, a0, swatch);
        shape.Quad(a1, d1, c1, b1, swatch);
    }

    /// <summary>Corner i of a hexagon, laid out so that face 3 looks along -X.</summary>
    static Vector3 Corner(float radius, int index)
    {
        return Ring(index, 6, radius);
    }

    static Vector3 Ring(float step, int sides, float radius)
    {
        float angle = (step / sides) * Mathf.PI * 2f + 30f * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }

    /// <summary>Which way face i looks.</summary>
    static Vector3 FaceNormal(int face)
    {
        return ((Corner(1f, face) + Corner(1f, face + 1)) * 0.5f).normalized;
    }
}
