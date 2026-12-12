using UnityEditor;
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
                                       TemplateMaterial, Palette, Swatches);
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
        box.center = new Vector3(0f, 1.6f, 0f);
        box.size = new Vector3(2.4f, 3.2f, 2.4f);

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

    static void Build(LowPoly.Shape shape)
    {
        // The courtyard it all stands on, a hexagon echoing the tile under it.
        Prism(shape, Ground, 0f, 0.14f, StoneDark);
        Prism(shape, Ground - 0.06f, 0.14f, 0.04f, Stone);

        const float WallTop = 0.88f;
        const float Outer = 1.26f;
        const float Inner = 0.99f;

        for (int face = 0; face < 6; face++)
        {
            if (face == GateFace)
                Gatehouse(shape, face, Inner, Outer, WallTop);
            else
            {
                Wall(shape, face, Inner, Outer, 0.14f, WallTop, Stone);
                Merlons(shape, face, Inner, Outer, WallTop);
            }
        }

        // A turret on every corner, which is what makes the hexagon read as a castle and not a pot.
        for (int corner = 0; corner < 6; corner++)
        {
            // Out on the corner, so each turret stands proud of the two wall faces that meet
            // there, but not so far out that it leans over the next cell: the tile's own corners
            // are 1.5 from the middle, and this reaches 1.46.
            var at = Corner(Outer - 0.08f, corner);
            float height = corner == GateFace || corner == (GateFace + 1) % 6 ? 1.42f : 1.12f;
            shape.Column(at + Vector3.up * 0.14f, 0.28f, 0.25f, height, 6, Stone, 30f);
            shape.Disc(at + Vector3.up * (0.14f + height), 0.25f, 6, StoneLight, 30f);
            Crown(shape, at + Vector3.up * (0.14f + height), 0.25f, 0.15f, 6);
        }

        Keep(shape);
    }

    /// <summary>The tower in the middle, with its roof, its flag and a window facing the road.</summary>
    static void Keep(LowPoly.Shape shape)
    {
        const float Radius = 0.66f;
        const float Height = 2.60f;
        var foot = Vector3.up * 0.18f;

        shape.Column(foot, Radius, Radius * 0.94f, Height, 6, Stone, 30f);
        shape.Disc(foot + Vector3.up * Height, Radius * 0.94f, 6, Roof, 30f);
        Crown(shape, foot + Vector3.up * Height, Radius * 0.94f, 0.22f, 6);

        // A band of darker stone where the keep meets the courtyard, so the two read apart.
        shape.Column(foot, Radius + 0.04f, Radius + 0.04f, 0.16f, 6, StoneDark, 30f);

        // The window over the gate: a shallow dark panel on the face the road arrives at.
        var outward = FaceNormal(GateFace);
        var across = Vector3.Cross(Vector3.up, outward) * 0.115f;
        var sill = foot + Vector3.up * 1.42f + outward * (Radius * 0.9f);
        shape.Quad(sill - across, sill - across + Vector3.up * 0.30f,
                   sill + across + Vector3.up * 0.30f, sill + across, StoneDark);
        Box(shape, sill - across * 1.5f + outward * 0.04f, sill + across * 1.5f + outward * 0.04f,
            sill + across * 1.5f, sill - across * 1.5f, -0.07f, 0f, StoneLight);

        var top = foot + Vector3.up * (Height + 0.22f);
        shape.Column(top, 0.035f, 0.03f, 1.0f, 4, TimberDark);

        var pole = top + Vector3.up * 0.98f;
        var wave = Vector3.Cross(Vector3.up, outward);
        shape.Quad(pole, pole - Vector3.up * 0.3f,
                   pole - Vector3.up * 0.34f + wave * 0.52f, pole - Vector3.up * 0.04f + wave * 0.52f, Flag);
        shape.Quad(pole - Vector3.up * 0.04f + wave * 0.52f, pole - Vector3.up * 0.34f + wave * 0.52f,
                   pole - Vector3.up * 0.3f, pole, Flag);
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

        Box(shape, o1, Vector3.Lerp(o1, o2, left), Vector3.Lerp(i1, i2, left), i1, 0.14f, top + 0.3f, Stone);
        Box(shape, Vector3.Lerp(o1, o2, right), o2, i2, Vector3.Lerp(i1, i2, right), 0.14f, top + 0.3f, Stone);

        // The wall carries straight on over the doorway, with one pale band of stone for the arch
        // so the opening has an edge instead of just stopping.
        Box(shape, Vector3.Lerp(o1, o2, left), Vector3.Lerp(o1, o2, right),
                   Vector3.Lerp(i1, i2, right), Vector3.Lerp(i1, i2, left), 0.86f, top + 0.3f, Stone);
        Box(shape, Vector3.Lerp(o1, o2, left), Vector3.Lerp(o1, o2, right),
                   Vector3.Lerp(i1, i2, right), Vector3.Lerp(i1, i2, left), 0.80f, 0.86f, StoneLight);

        // The door itself, set a little inside the arch so the stone frames it.
        var d1 = Vector3.Lerp(o1, o2, left + 0.07f);
        var d2 = Vector3.Lerp(o1, o2, right - 0.07f);
        var inward = FaceNormal(face) * -0.14f;
        Box(shape, d1 + inward, d2 + inward,
            Vector3.Lerp(i1, i2, right - 0.07f), Vector3.Lerp(i1, i2, left + 0.07f), 0.14f, 0.80f, Timber);

        // Two bands of iron across the door.
        for (int band = 0; band < 2; band++)
        {
            float y = 0.32f + band * 0.28f;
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
