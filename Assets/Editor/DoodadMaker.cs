using System.Collections.Generic;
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
        var material = MakePalette();
        var outline = MakeOutlineMaterial();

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
    static void Cacti(Shape shape, System.Random random)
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
    static void DesertRocks(Shape shape, System.Random random)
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
    static void ObsidianShards(Shape shape, System.Random random)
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
    static void BurntTrunks(Shape shape, System.Random random)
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
    static void Reeds(Shape shape, System.Random random)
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
    static void Stumps(Shape shape, System.Random random)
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

    delegate void Recipe(Shape shape, System.Random random);

    static void Build(string name, Material material, Material outlineMaterial, Recipe recipe)
    {
        var shape = new Shape();
        recipe(shape, new System.Random(name.GetHashCode()));

        var mesh = shape.ToMesh(name);
        string meshPath = Folder + "Mesh_Doodad_" + name + ".asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var shell = Shell(mesh, name);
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

    const float OutlineWidth = 0.05f;

    /// <summary>
    /// The mesh turned inside out and pushed outwards along smoothed normals. Backface culling
    /// hides all of it except the rim that sticks out past the model, which is the outline.
    /// The normals have to be smoothed across the seams first: the model's own are per face, so
    /// pushing along them would tear the shell open at every edge.
    /// </summary>
    static Mesh Shell(Mesh mesh, string name)
    {
        var vertices = mesh.vertices;
        var normals = mesh.normals;

        var smoothed = new Dictionary<Vector3, Vector3>();
        var keys = new Vector3[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            keys[i] = new Vector3(Mathf.Round(vertices[i].x * 1000f),
                                  Mathf.Round(vertices[i].y * 1000f),
                                  Mathf.Round(vertices[i].z * 1000f));
            Vector3 sum;
            smoothed[keys[i]] = smoothed.TryGetValue(keys[i], out sum) ? sum + normals[i] : normals[i];
        }

        var pushed = new Vector3[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
            pushed[i] = vertices[i] + smoothed[keys[i]].normalized * OutlineWidth;

        var triangles = mesh.triangles;
        var flipped = new int[triangles.Length];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            flipped[i] = triangles[i + 2];
            flipped[i + 1] = triangles[i + 1];
            flipped[i + 2] = triangles[i];
        }

        var shell = new Mesh { name = "Mesh_Doodad_" + name + "_Outline" };
        shell.vertices = pushed;
        shell.triangles = flipped;
        shell.RecalculateNormals();
        shell.RecalculateBounds();
        return shell;
    }

    /// <summary>Flat black, unlit, shared by every doodad's outline.</summary>
    static Material MakeOutlineMaterial()
    {
        string path = Folder + "Mat_Doodad_Outline.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Unlit/Color"));
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = Shader.Find("Unlit/Color");
        material.color = new Color(0.06f, 0.05f, 0.06f);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>One small texture of flat colours that every doodad samples.</summary>
    static Material MakePalette()
    {
        int size = Swatches * 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, Palette[(y / 32) * Swatches + (x / 32)]);

        texture.Apply();
        System.IO.File.WriteAllBytes(PalettePath, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(PalettePath, ImportAssetOptions.ForceUpdate);

        var importer = (TextureImporter)AssetImporter.GetAtPath(PalettePath);
        importer.filterMode = FilterMode.Point;       // no bleeding between swatches
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        AssetDatabase.DeleteAsset(MaterialPath);
        AssetDatabase.CopyAsset(TemplateMaterial, MaterialPath);
        AssetDatabase.ImportAsset(MaterialPath, ImportAssetOptions.ForceUpdate);

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(PalettePath);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>
    /// A mesh under construction. Every face gets its own vertices so the shading stays flat,
    /// and every vertex points at the middle of one palette swatch.
    /// </summary>
    class Shape
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = "Mesh_Doodad_" + name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int swatch)
        {
            var uv = SwatchUV(swatch);
            triangles.Add(vertices.Count);
            triangles.Add(vertices.Count + 1);
            triangles.Add(vertices.Count + 2);

            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int swatch)
        {
            Triangle(a, b, c, swatch);
            Triangle(a, c, d, swatch);
        }

        /// <summary>A tapered column standing at a point.</summary>
        public void Column(Vector3 at, float bottom, float top, float height, int sides, int swatch)
        {
            if (height <= 0f)
                return;

            for (int i = 0; i < sides; i++)
            {
                var b1 = at + Ring(i, sides, bottom);
                var b2 = at + Ring(i + 1, sides, bottom);
                var t1 = at + Vector3.up * height + Ring(i, sides, top);
                var t2 = at + Vector3.up * height + Ring(i + 1, sides, top);
                Quad(b1, t1, t2, b2, swatch);
            }
        }

        /// <summary>A flat cap, for the cut top of a stump.</summary>
        public void Disc(Vector3 at, float radius, int sides, int swatch)
        {
            for (int i = 0; i < sides; i++)
                Triangle(at, at + Ring(i + 1, sides, radius), at + Ring(i, sides, radius), swatch);
        }

        /// <summary>A rounded cap, for the top of a cactus or a cushion of moss.</summary>
        public void Dome(Vector3 at, float radius, int sides, int swatch)
        {
            var top = at + Vector3.up * radius * 0.9f;
            for (int i = 0; i < sides; i++)
            {
                var a = at + Ring(i, sides, radius);
                var b = at + Ring(i + 1, sides, radius);
                Triangle(a, top, b, swatch);
                Triangle(at, a, b, swatch);
            }
        }

        /// <summary>A spike from one point to another, square in section: obsidian, thorns.</summary>
        public void Spike(Vector3 from, Vector3 to, float radius, int sides, int swatch)
        {
            for (int i = 0; i < sides; i++)
            {
                var a = from + Ring(i, sides, radius);
                var b = from + Ring(i + 1, sides, radius);
                Triangle(a, to, b, swatch);
                Triangle(from, a, b, swatch);
            }
        }

        /// <summary>A limb between two points: arms, roots, fallen branches.</summary>
        public void Beam(Vector3 from, Vector3 to, float radius, int swatch)
        {
            var along = (to - from).normalized;
            var side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized * radius;
            var up = Vector3.Cross(along, side).normalized * radius;

            Vector3[] near = { from + side + up, from - side + up, from - side - up, from + side - up };
            Vector3[] far = { to + side + up, to - side + up, to - side - up, to + side - up };

            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(near[i], far[i], far[j], near[j], swatch);
            }

            Quad(far[0], far[1], far[2], far[3], swatch);
        }

        /// <summary>A thin tapering blade: reeds, grass, feathers.</summary>
        public void Blade(Vector3 from, Vector3 to, float width, int swatch)
        {
            var along = (to - from).normalized;
            var side = Vector3.Cross(along, Vector3.up).normalized;
            if (side.sqrMagnitude < 0.01f)
                side = Vector3.right;
            side *= width * 0.5f;

            // Two blades crossed, so it reads from any angle.
            var other = Vector3.Cross(along, side).normalized * width * 0.5f;
            BothSides(from - side, from + side, to + side * 0.15f, to - side * 0.15f, swatch);
            BothSides(from - other, from + other, to + other * 0.15f, to - other * 0.15f, swatch);
        }

        void BothSides(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int swatch)
        {
            Quad(a, b, c, d, swatch);
            Quad(d, c, b, a, swatch);
        }

        /// <summary>A boulder: a squat block with every corner knocked about.</summary>
        public void Rock(Vector3 at, float size, System.Random random, int swatch)
        {
            int sides = 5 + random.Next(2);
            float height = size * (0.6f + (float)random.NextDouble() * 0.5f);
            var top = at + Vector3.up * height;

            var lower = new Vector3[sides];
            var upper = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float jitter = 0.75f + (float)random.NextDouble() * 0.5f;
                lower[i] = at + Ring(i, sides, size * jitter);
                upper[i] = top + Ring(i, sides, size * jitter * 0.55f)
                               + Vector3.up * ((float)random.NextDouble() * size * 0.25f);
            }

            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Quad(lower[i], upper[i], upper[j], lower[j], swatch);
                Triangle(top, upper[j], upper[i], swatch);
            }
        }

        static Vector3 Ring(int step, int sides, float radius)
        {
            float angle = step / (float)sides * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        static Vector2 SwatchUV(int swatch)
        {
            return new Vector2((swatch % Swatches + 0.5f) / Swatches, (swatch / Swatches + 0.5f) / Swatches);
        }
    }
}
