using System.Collections.Generic;
using LowPolyArt;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the scatter that sits on top of map tiles - cacti, boulders, obsidian, burnt trunks,
/// reeds, stumps - as low-poly meshes made from cones, columns and jittered blocks.
///
/// The 2018 forest works the same way underneath: its texture is nothing but flat green with
/// circles where the cone tops unwrap, so the whole look is in the geometry. These are built to
/// match that - flat shaded, a handful of colours, no detail that a texture would have to carry.
/// Every doodad shares one small palette texture, so they are one material and one draw call each.
///
/// Run with -executeMethod DoodadMaker.MakeAll, or tools/make-doodads.sh.
/// </summary>
public static class DoodadMaker
{
    const string Folder = "Assets/Prefabs 2.0/Map Stuff/Decorations/Generated/";
    const string PalettePath = Folder + "Img_Doodad_Palette.png";
    const string MaterialPath = Folder + "Mat_Doodads.mat";
    const string TemplateMaterial = "Assets/Prefabs 2.0/Map Stuff/Decorations/Forest/Mat_Forest.mat";
    const int Swatches = 4;          // a 4x4 grid of flat colours

    // Which swatch is which. The palette is small on purpose: a biome reads by its shapes.
    const int CactusGreen = 0, CactusDark = 1, SandRock = 2, SandRockDark = 3;
    const int Obsidian = 4, ObsidianEdge = 5, Charcoal = 6, CharcoalPale = 7;
    const int ReedGreen = 8, ReedDry = 9, WetWood = 10, CutWood = 11;
    const int Moss = 12, Bone = 13, EmberRed = 14, Shadow = 15;

    static readonly Color[] Palette =
    {
        new Color(0.26f, 0.44f, 0.25f), new Color(0.18f, 0.32f, 0.19f),
        new Color(0.56f, 0.59f, 0.55f), new Color(0.39f, 0.42f, 0.39f),
        new Color(0.09f, 0.10f, 0.13f), new Color(0.23f, 0.25f, 0.33f),
        new Color(0.16f, 0.17f, 0.20f), new Color(0.31f, 0.32f, 0.35f),
        new Color(0.33f, 0.48f, 0.21f), new Color(0.58f, 0.52f, 0.26f),
        new Color(0.22f, 0.20f, 0.16f), new Color(0.34f, 0.32f, 0.25f),
        new Color(0.33f, 0.42f, 0.24f), new Color(0.80f, 0.78f, 0.70f),
        new Color(0.72f, 0.26f, 0.10f), new Color(0.10f, 0.09f, 0.09f),
    };

    public static void MakeAll()
    {
        System.IO.Directory.CreateDirectory(Folder);
        var material = LowPoly.Palette(PalettePath, MaterialPath, Palette, Swatches, TemplateMaterial);
        var outline = LowPoly.OutlineMaterial(Folder + "Mat_Doodad_Outline.mat");

        Build("Cacti", material, outline, Cacti);
        Build("DesertRocks", material, outline, DesertRocks);
        Build("Obsidian", material, outline, ObsidianShards);
        Build("BurntTrunks", material, outline, BurntTrunks);
        Build("Reeds", material, outline, Reeds);
        Build("Stumps", material, outline, Stumps);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[DoodadMaker] done");

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    // ---------------------------------------------------------------- the doodads

    /// <summary>Saguaro and barrel cacti, the tall ones with an arm or two.</summary>
    static void Cacti(LowPoly.Shape shape, System.Random random)
    {
        int tall = 2 + random.Next(2);
        for (int i = 0; i < tall; i++)
        {
            var at = Scatter(random, 0.85f);
            float height = 1.5f + (float)random.NextDouble() * 0.9f;
            shape.Column(at, 0.17f, 0.15f, height, 7, CactusGreen);
            shape.Dome(at + Vector3.up * height, 0.15f, 7, CactusGreen);

            int arms = random.Next(3);
            for (int a = 0; a < arms; a++)
            {
                float side = random.Next(2) == 0 ? 1f : -1f;
                float up = height * (0.35f + (float)random.NextDouble() * 0.3f);
                var elbow = at + new Vector3(side * 0.3f, up, (float)random.NextDouble() * 0.2f - 0.1f);

                shape.Column(at + Vector3.up * up, 0.1f, 0.1f, 0.0f, 6, CactusDark);
                shape.Beam(at + Vector3.up * up, elbow, 0.1f, CactusDark);
                shape.Column(elbow, 0.1f, 0.095f, 0.35f + (float)random.NextDouble() * 0.3f, 6, CactusGreen);
            }
        }

        for (int i = 0; i < 3; i++)
            shape.Dome(Scatter(random, 1.0f), 0.18f + (float)random.NextDouble() * 0.1f, 7, CactusDark);
    }

    /// <summary>Weathered boulders, with a bleached bone or two in the sand.</summary>
    static void DesertRocks(LowPoly.Shape shape, System.Random random)
    {
        int rocks = 4 + random.Next(3);
        for (int i = 0; i < rocks; i++)
        {
            float size = 0.25f + (float)random.NextDouble() * 0.45f;
            shape.Rock(Scatter(random, 1.0f), size, random, i % 3 == 0 ? SandRockDark : SandRock);
        }

        for (int i = 0; i < 2; i++)
        {
            var at = Scatter(random, 0.9f);
            var to = at + new Vector3((float)random.NextDouble() * 0.4f - 0.2f, 0.03f, (float)random.NextDouble() * 0.4f - 0.2f);
            shape.Beam(at + Vector3.up * 0.05f, to, 0.035f, Bone);
        }
    }

    /// <summary>Shards of volcanic glass standing out of the ash, a few still glowing at the base.</summary>
    static void ObsidianShards(LowPoly.Shape shape, System.Random random)
    {
        int shards = 6 + random.Next(4);
        for (int i = 0; i < shards; i++)
        {
            var at = Scatter(random, 1.0f);
            float height = 0.75f + (float)random.NextDouble() * 1.25f;
            float lean = (float)random.NextDouble() * 0.25f;
            var tip = at + new Vector3((float)random.NextDouble() * lean - lean * 0.5f, height,
                                       (float)random.NextDouble() * lean - lean * 0.5f);

            shape.Spike(at, tip, 0.15f + (float)random.NextDouble() * 0.12f, 4,
                        i % 4 == 0 ? ObsidianEdge : Obsidian);

            if (i % 3 == 0)
                shape.Dome(at, 0.13f, 6, EmberRed);
        }
    }

    /// <summary>What is left of a forest after the mountain went off.</summary>
    static void BurntTrunks(LowPoly.Shape shape, System.Random random)
    {
        int trunks = 4 + random.Next(4);
        for (int i = 0; i < trunks; i++)
        {
            var at = Scatter(random, 0.95f);
            float height = 0.9f + (float)random.NextDouble() * 1.3f;
            bool snapped = random.Next(3) == 0;

            shape.Column(at, 0.1f, snapped ? 0.07f : 0.05f, height, 5, Charcoal);

            if (snapped)
            {
                var top = at + Vector3.up * height;
                shape.Beam(top, top + new Vector3(0.35f, -0.15f, 0.1f), 0.055f, CharcoalPale);
            }
            else if (random.Next(2) == 0)
            {
                var fork = at + Vector3.up * (height * 0.7f);
                shape.Beam(fork, fork + new Vector3(-0.3f, 0.25f, 0.05f), 0.04f, Charcoal);
            }
        }

        for (int i = 0; i < 3; i++)
            shape.Rock(Scatter(random, 1.0f), 0.15f + (float)random.NextDouble() * 0.2f, random, CharcoalPale);
    }

    /// <summary>A stand of reeds, the sort that hides a crocodile.</summary>
    static void Reeds(LowPoly.Shape shape, System.Random random)
    {
        int blades = 19 + random.Next(7);
        for (int i = 0; i < blades; i++)
        {
            var at = Scatter(random, 1.05f);
            float height = 0.55f + (float)random.NextDouble() * 0.75f;
            var bend = new Vector3((float)random.NextDouble() * 0.4f - 0.2f, height,
                                   (float)random.NextDouble() * 0.4f - 0.2f);

            shape.Blade(at, at + bend, 0.26f, i % 7 == 0 ? ReedDry : ReedGreen);
        }

        for (int i = 0; i < 2; i++)
            shape.Dome(Scatter(random, 0.8f), 0.2f, 6, Moss);
    }

    /// <summary>Rotting stumps with their roots in the water, and moss on everything.</summary>
    static void Stumps(LowPoly.Shape shape, System.Random random)
    {
        int stumps = 2 + random.Next(2);
        for (int i = 0; i < stumps; i++)
        {
            var at = Scatter(random, 0.7f);
            float height = 0.5f + (float)random.NextDouble() * 0.6f;
            float radius = 0.34f + (float)random.NextDouble() * 0.16f;

            shape.Column(at, radius, radius * 0.85f, height, 7, WetWood);
            shape.Disc(at + Vector3.up * height, radius * 0.85f, 7, CutWood);

            int roots = 3 + random.Next(3);
            for (int r = 0; r < roots; r++)
            {
                float angle = (r / (float)roots) * Mathf.PI * 2f + (float)random.NextDouble();
                var out1 = at + new Vector3(Mathf.Cos(angle), 0.02f, Mathf.Sin(angle)) * (radius + 0.25f);
                shape.Beam(at + Vector3.up * 0.1f, out1, 0.09f, WetWood);
            }

            shape.Dome(at + Vector3.up * height, radius * 0.5f, 6, Moss);
        }

        for (int i = 0; i < 4; i++)
            shape.Blade(Scatter(random, 1.0f), Scatter(random, 1.0f) + Vector3.up * 0.5f, 0.16f, ReedGreen);
    }

    static Vector3 Scatter(System.Random random, float reach)
    {
        // Inside the hex, not in a neat circle: sampled in a square and pulled in a little.
        float x = ((float)random.NextDouble() * 2f - 1f) * reach;
        float z = ((float)random.NextDouble() * 2f - 1f) * reach * 0.85f;
        return new Vector3(x, 0f, z);
    }

    // ---------------------------------------------------------------- building and saving

    const float OutlineWidth = 0.05f;

    delegate void Recipe(LowPoly.Shape shape, System.Random random);

    static void Build(string name, Material material, Material outlineMaterial, Recipe recipe)
    {
        var shape = new LowPoly.Shape(Swatches);
        recipe(shape, new System.Random(name.GetHashCode()));

        var mesh = shape.ToMesh("Mesh_Doodad_" + name);
        string meshPath = Folder + "Mesh_Doodad_" + name + ".asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var shell = LowPoly.Shell(mesh, "Mesh_Doodad_" + name, OutlineWidth);
        AssetDatabase.AddObjectToAsset(shell, mesh);

        var doodad = new GameObject("Prefab_Doodad_" + name);
        doodad.tag = "Decoration";
        doodad.AddComponent<MeshFilter>().sharedMesh = mesh;
        doodad.AddComponent<MeshRenderer>().sharedMaterial = material;
        doodad.AddComponent<SnapToHexGrid>();
        doodad.AddComponent<RandomHexOrientation>();

        // The 2018 tiles and trees have their black outlines painted into the texture. These are
        // not painted, so they get the outline the other way: the same mesh a little fatter, turned
        // inside out and black, which only shows past the silhouette.
        var hull = new GameObject("Outline");
        hull.transform.SetParent(doodad.transform, false);
        hull.AddComponent<MeshFilter>().sharedMesh = shell;
        hull.AddComponent<MeshRenderer>().sharedMaterial = outlineMaterial;

        PrefabUtility.SaveAsPrefabAsset(doodad, Folder + "Prefab_Doodad_" + name + ".prefab");
        Object.DestroyImmediate(doodad);

        Debug.Log("[DoodadMaker] " + name + ": " + mesh.vertexCount + " vertices");
    }
}
