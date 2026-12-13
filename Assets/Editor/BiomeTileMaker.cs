using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Paints new map tiles in the style of the hand-painted 2018 ones, and makes the material and
/// prefab for each.
///
/// Every tile in the game shares one mesh (Fbx_MapTile) whose UVs are already laid out as a top
/// hexagon, a bottom hexagon and six side quads. That means a new biome is a texture and nothing
/// else - no modelling, no UV work, and no chance of a seam.
///
/// The atlas is painted from the mesh rather than drawn by hand: each pixel is mapped back to the
/// point on the tile it belongs to, so the ground colour lands on the top face and spills a little
/// way down the sides, exactly as the painted originals do, and the island edges get the black
/// outline the look depends on.
///
/// Run with -executeMethod BiomeTileMaker.MakeAll, or tools/make-tiles.sh.
/// </summary>
public static class BiomeTileMaker
{
    const string TileFolder = "Assets/Prefabs 2.0/Map Stuff/Tiles/";
    const string MeshAsset = TileFolder + "Fbx_MapTile.fbx";
    const string TemplateMaterial = TileFolder + "Mat_Grass.mat";
    const string TemplatePrefab = TileFolder + "Prefab_MapTile_Grass.prefab";
    const int Size = 512;

    /// <summary>
    /// A tile's colour table. Public because it is also what <see cref="MosaicMaker"/> fills in,
    /// one entry per colour in a picture: a new tile is a table entry and nothing else.
    /// </summary>
    public class Biome
    {
        public string Name;
        public Color Ground;        // the top face
        public Color GroundDark;    // its shaded blotches
        public Color Rock;          // the sides and underside
        public Color RockDark;
        public Color Fleck;         // sparse specks on the ground
        public float FleckChance;
        public float Spill;         // how far the ground runs over the rim, 0..1 of the tile's height
        public float Roughness;     // how broken the spill's edge is
        public float Grain;         // how strong the blotches are
        public Color Water;         // standing water in this biome
        public Color Road;          // where feet have worn the ground through
        public Color RoadDark;
        public Color Cliff;         // the face of a hill, under the tile on top
        public Color CliffDark;

        /// <summary>
        /// The same biome as bare rock, for the tiles stacked under a raised one. Only their
        /// sides show, so the top is rock too and nothing spills over the rim: a column of these
        /// reads as one cliff face rather than as a pile of lids.
        /// </summary>
        public Biome AsCliff()
        {
            // Nearly flat in tone on purpose. The side pattern repeats identically on every tile
            // of a stack, so the more blotching it carries the more a hill looks like a pile of
            // pancakes instead of one rock face. Level_01's dirt columns are almost plain brown.
            return new Biome {
                Name = Name + "Cliff",
                Ground = Cliff, GroundDark = CliffDark,
                Rock = Cliff, RockDark = CliffDark,
                Fleck = CliffDark, FleckChance = 0f,
                Spill = 0f, Roughness = Roughness, Grain = Grain * 0.3f,
            };
        }

        /// <summary>The same biome with its top faces worn down to a path.</summary>
        public Biome AsRoad()
        {
            return new Biome {
                Name = Name + "Road",
                Ground = Road, GroundDark = RoadDark,
                Rock = Rock, RockDark = RockDark,
                Fleck = RoadDark, FleckChance = FleckChance * 0.4f,
                Spill = Spill * 0.7f, Roughness = Roughness, Grain = Grain * 0.8f,
            };
        }
    }

    static readonly Biome[] Biomes =
    {
        new Biome {
            Name = "Desert",
            Ground = new Color(0.85f, 0.71f, 0.43f), GroundDark = new Color(0.72f, 0.57f, 0.33f),
            Rock = new Color(0.62f, 0.46f, 0.30f), RockDark = new Color(0.47f, 0.34f, 0.22f),
            Fleck = new Color(0.92f, 0.84f, 0.62f), FleckChance = 0.006f,
            Spill = 0.16f, Roughness = 0.5f, Grain = 0.55f,
            Water = new Color(0.09f, 0.42f, 0.44f),   // an oasis, clear over pale sand
            Road = new Color(0.58f, 0.42f, 0.22f), RoadDark = new Color(0.44f, 0.31f, 0.16f),
            Cliff = new Color(0.56f, 0.36f, 0.22f), CliffDark = new Color(0.41f, 0.25f, 0.15f),
        },
        new Biome {
            Name = "Ash",
            Ground = new Color(0.25f, 0.27f, 0.31f), GroundDark = new Color(0.14f, 0.16f, 0.19f),
            Rock = new Color(0.16f, 0.17f, 0.21f), RockDark = new Color(0.09f, 0.10f, 0.13f),
            Fleck = new Color(0.85f, 0.35f, 0.10f), FleckChance = 0.0035f,  // embers in the ash
            Spill = 0.22f, Roughness = 1.0f, Grain = 0.75f,
            Water = new Color(0.14f, 0.16f, 0.19f),   // cold, ash-choked slate
            Road = new Color(0.11f, 0.09f, 0.10f), RoadDark = new Color(0.06f, 0.05f, 0.06f),
            Cliff = new Color(0.14f, 0.14f, 0.17f), CliffDark = new Color(0.08f, 0.08f, 0.10f),
        },
        new Biome {
            Name = "Swamp",
            Ground = new Color(0.40f, 0.44f, 0.21f), GroundDark = new Color(0.20f, 0.23f, 0.12f),
            Rock = new Color(0.30f, 0.25f, 0.17f), RockDark = new Color(0.18f, 0.15f, 0.11f),
            Fleck = new Color(0.33f, 0.27f, 0.14f), FleckChance = 0.018f,   // peat showing through
            Spill = 0.30f, Roughness = 0.9f, Grain = 1.0f,
            Water = new Color(0.15f, 0.20f, 0.14f),   // standing peat water
            Road = new Color(0.46f, 0.35f, 0.21f), RoadDark = new Color(0.30f, 0.22f, 0.13f),
            Cliff = new Color(0.28f, 0.22f, 0.15f), CliffDark = new Color(0.18f, 0.14f, 0.10f),
        },
    };

    public static void MakeAll()
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshAsset);
        if (mesh == null)
        {
            Debug.LogError("[BiomeTileMaker] no tile mesh at " + MeshAsset);
            Quit(1);
            return;
        }

        foreach (var biome in Biomes)
        {
            MakeTile(mesh, biome);

            // The path has to be the same ground, worn: the 2018 dirt tile is orange, which is
            // right on a green map and reads as a clay road dropped on ash or on sand.
            if (biome.Road != default(Color))
                MakeTile(mesh, biome.AsRoad());

            // What a hill is built out of: the body of the stack under a raised tile.
            MakeTile(mesh, biome.AsCliff());

            MakeWater(biome);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BiomeTileMaker] done: " + Biomes.Length + " biomes");
        Quit(0);
    }

    /// <summary>
    /// Paints one tile into a folder of its own and hands back its material, with no prefab and no
    /// road or cliff variant. A map tile needs a prefab because a level places it; a mosaic tile is
    /// only ever a colour put on a renderer.
    /// </summary>
    public static Material PaintInto(Mesh mesh, Biome biome, string folder)
    {
        string texturePath = folder + "Img_" + biome.Name + ".png";
        File.WriteAllBytes(texturePath, Paint(mesh, biome).EncodeToPNG());
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);

        string materialPath = folder + "Mat_" + biome.Name + ".mat";
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CopyAsset(TemplateMaterial, materialPath);
        AssetDatabase.ImportAsset(materialPath, ImportAssetOptions.ForceUpdate);

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>Paints one tile's atlas and saves its material and prefab.</summary>
    static void MakeTile(Mesh mesh, Biome biome)
    {
        string texturePath = TileFolder + "Img_" + biome.Name + ".png";
        File.WriteAllBytes(texturePath, Paint(mesh, biome).EncodeToPNG());
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
        Debug.Log("[BiomeTileMaker] painted " + texturePath);

        string materialPath = TileFolder + "Mat_" + biome.Name + ".mat";
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CopyAsset(TemplateMaterial, materialPath);
        AssetDatabase.ImportAsset(materialPath, ImportAssetOptions.ForceUpdate);

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        EditorUtility.SetDirty(material);

        string prefabPath = TileFolder + "Prefab_MapTile_" + biome.Name + ".prefab";
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefab);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(template);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = "Prefab_MapTile_" + biome.Name;
        instance.GetComponentInChildren<MeshRenderer>().sharedMaterial = material;
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);

        Debug.Log("[BiomeTileMaker] made " + prefabPath);
    }

    /// <summary>
    /// Water in this biome. The water tile has no texture at all - it is the same mesh under a flat
    /// colour with the shared bump map for the ripple - so a biome's pond is one colour change, and
    /// the royal blue that suits a grass map stops looking like a swimming pool in a swamp.
    /// </summary>
    static void MakeWater(Biome biome)
    {
        if (biome.Water == default(Color))
            return;

        string materialPath = TileFolder + "Mat_Water_" + biome.Name + ".mat";
        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CopyAsset(TileFolder + "Mat_Water.mat", materialPath);
        AssetDatabase.ImportAsset(materialPath, ImportAssetOptions.ForceUpdate);

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        material.color = biome.Water;
        EditorUtility.SetDirty(material);

        string prefabPath = TileFolder + "Prefab_MapTile_Water_" + biome.Name + ".prefab";
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(TileFolder + "Prefab_MapTile_Water.prefab");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(template);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = "Prefab_MapTile_Water_" + biome.Name;
        instance.GetComponentInChildren<MeshRenderer>().sharedMaterial = material;
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);

        Debug.Log("[BiomeTileMaker] made " + prefabPath);
    }

    /// <summary>Paints one atlas by walking the mesh's triangles across the texture.</summary>
    static Texture2D Paint(Mesh mesh, Biome biome)
    {
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var uv = mesh.uv;
        var triangles = mesh.triangles;
        var bounds = mesh.bounds;

        var pixels = new Color[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = biome.RockDark;                 // what shows through if anything bleeds

        var painted = new bool[Size * Size];
        Random.InitState(biome.Name.GetHashCode());
        var seed = new Vector2(Random.value * 100f, Random.value * 100f);

        for (int t = 0; t < triangles.Length; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
            FillTriangle(pixels, painted, uv[a], uv[b], uv[c], (x, y, z) =>
            {
                var point = vertices[a] * x + vertices[b] * y + vertices[c] * z;
                var normal = (normals[a] * x + normals[b] * y + normals[c] * z).normalized;
                return Shade(point, normal, bounds, biome, seed);
            });
        }

        Outline(pixels, uv, triangles);
        Bleed(pixels, painted);

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    /// <summary>What colour the tile is at one point on its surface.</summary>
    static Color Shade(Vector3 point, Vector3 normal, Bounds bounds, Biome biome, Vector2 seed)
    {
        float height = Mathf.InverseLerp(bounds.min.y, bounds.max.y, point.y);
        bool facingUp = normal.y > 0.5f;

        // On the sides, the ground colour runs a little way over the rim with a broken edge,
        // which is what stops a tile looking like a painted cylinder.
        float edge = Noise(new Vector2(point.x, point.z) * 6f + seed, 1) - 0.5f;
        float spill = 1f - biome.Spill - edge * 0.12f * biome.Roughness;
        bool ground = facingUp || height > spill;

        var light = ground ? biome.Ground : biome.Rock;
        var dark = ground ? biome.GroundDark : biome.RockDark;

        // Two scales of blotching, so it reads as painted rather than as noise. Flat faces are
        // sampled across the ground; the sides are sampled around the tile and up it, or the
        // underside, where every pixel is at one height, comes out striped.
        bool flat = Mathf.Abs(normal.y) > 0.5f;
        var where = flat
            ? new Vector2(point.x, point.z)
            : new Vector2(point.x + point.z, point.y * 3f);
        float blotch = Noise(where * 1.6f + seed, 2) * 0.78f + Noise(where * 6.0f + seed * 1.7f, 3) * 0.22f;
        var colour = Color.Lerp(dark, light, Mathf.Clamp01(0.5f + (blotch - 0.5f) * (1f + biome.Grain)));

        // The undersides sit in shadow, as they do on the originals.
        if (normal.y < -0.5f)
            colour *= 0.75f;
        else if (!ground)
            colour *= Mathf.Lerp(0.82f, 1f, height);

        if (ground && biome.FleckChance > 0f && Noise(where * 26f + seed * 3.3f, 4) > 1f - biome.FleckChance * 24f)
            colour = Color.Lerp(colour, biome.Fleck, 0.65f);

        return colour;
    }

    static float Noise(Vector2 at, int octave)
    {
        return Mathf.PerlinNoise(at.x + octave * 37.1f, at.y + octave * 11.7f);
    }

    delegate Color Sampler(float a, float b, float c);

    /// <summary>Fills one triangle of UV space, handing each pixel back its place on the mesh.</summary>
    static void FillTriangle(Color[] pixels, bool[] painted, Vector2 ua, Vector2 ub, Vector2 uc, Sampler sampler)
    {
        var pa = ToPixel(ua);
        var pb = ToPixel(ub);
        var pc = ToPixel(uc);

        int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x))) - 1);
        int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x))) + 1);
        int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y))) - 1);
        int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y))) + 1);

        float area = Cross(pb - pa, pc - pa);
        if (Mathf.Abs(area) < 0.0001f)
            return;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float wa = Cross(pb - p, pc - p) / area;
                float wb = Cross(pc - p, pa - p) / area;
                float wc = 1f - wa - wb;

                // A whisker of slack, so neighbouring triangles leave no hairline between them.
                if (wa < -0.004f || wb < -0.004f || wc < -0.004f)
                    continue;

                int index = y * Size + x;
                pixels[index] = sampler(Mathf.Clamp01(wa), Mathf.Clamp01(wb), Mathf.Clamp01(wc));
                painted[index] = true;
            }
        }
    }

    /// <summary>
    /// Draws the black line around each island. The 2018 textures have it painted in, and without
    /// it the hexes melt into one another on the map.
    /// </summary>
    static void Outline(Color[] pixels, Vector2[] uv, int[] triangles)
    {
        var count = new Dictionary<long, int>();
        var ends = new Dictionary<long, Vector2[]>();

        for (int t = 0; t < triangles.Length; t += 3)
        {
            for (int e = 0; e < 3; e++)
            {
                var u1 = uv[triangles[t + e]];
                var u2 = uv[triangles[t + (e + 1) % 3]];
                long key = EdgeKey(u1, u2);

                count[key] = count.ContainsKey(key) ? count[key] + 1 : 1;
                ends[key] = new[] { u1, u2 };
            }
        }

        foreach (var pair in count)
        {
            if (pair.Value != 1)        // an edge inside an island, not its border
                continue;

            var line = ends[pair.Key];
            DrawLine(pixels, ToPixel(line[0]), ToPixel(line[1]));
        }
    }

    static long EdgeKey(Vector2 u1, Vector2 u2)
    {
        long a = Key(u1), b = Key(u2);
        return a < b ? a * 1000003L + b : b * 1000003L + a;
    }

    static long Key(Vector2 u)
    {
        return Mathf.RoundToInt(u.x * 2048f) * 4096L + Mathf.RoundToInt(u.y * 2048f);
    }

    static void DrawLine(Color[] pixels, Vector2 from, Vector2 to)
    {
        var ink = new Color(0.06f, 0.05f, 0.05f);
        const float Width = 2.2f;

        int steps = Mathf.CeilToInt((to - from).magnitude * 2f) + 1;
        for (int i = 0; i <= steps; i++)
        {
            var at = Vector2.Lerp(from, to, i / (float)steps);
            for (int y = Mathf.FloorToInt(at.y - Width); y <= Mathf.CeilToInt(at.y + Width); y++)
            {
                for (int x = Mathf.FloorToInt(at.x - Width); x <= Mathf.CeilToInt(at.x + Width); x++)
                {
                    if (x < 0 || y < 0 || x >= Size || y >= Size)
                        continue;

                    float away = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), at);
                    if (away > Width)
                        continue;

                    int index = y * Size + x;
                    pixels[index] = Color.Lerp(ink, pixels[index], Mathf.Clamp01(away / Width - 0.25f));
                }
            }
        }
    }

    /// <summary>Spreads the painted colours one step outwards, so filtering cannot pull in the gaps.</summary>
    static void Bleed(Color[] pixels, bool[] painted)
    {
        var grown = (bool[])painted.Clone();

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int index = y * Size + x;
                if (painted[index])
                    continue;

                for (int dy = -2; dy <= 2 && !grown[index]; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Size || ny >= Size)
                            continue;

                        if (painted[ny * Size + nx])
                        {
                            pixels[index] = pixels[ny * Size + nx];
                            grown[index] = true;
                            break;
                        }
                    }
                }
            }
        }
    }

    static Vector2 ToPixel(Vector2 uv)
    {
        return new Vector2(uv.x * Size, uv.y * Size);
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    static void Quit(int code)
    {
        if (Application.isBatchMode)
            EditorApplication.Exit(code);
    }
}
