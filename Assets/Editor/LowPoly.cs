using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The shared way this project builds a model in code: a mesh assembled from cones, columns,
/// beams and blocks, every face flat shaded and pointed at one swatch of a small palette texture,
/// with a black outline made from the mesh turned inside out.
///
/// The 2018 art works the same way underneath - its trees are flat green with the outlines painted
/// into the texture - so anything generated here sits beside it rather than next to it.
/// Used by DoodadMaker and CastleMaker.
/// </summary>
public static class LowPoly
{
    /// <summary>
    /// The mesh turned inside out and pushed outwards along smoothed normals. Backface culling
    /// hides all of it except the rim that sticks out past the model, which is the outline.
    /// The normals have to be smoothed across the seams first: the model's own are per face, so
    /// pushing along them would tear the shell open at every edge.
    /// </summary>
    public static Mesh Shell(Mesh mesh, string name, float width)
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
            pushed[i] = vertices[i] + smoothed[keys[i]].normalized * width;

        var triangles = mesh.triangles;
        var flipped = new int[triangles.Length];
        for (int i = 0; i < triangles.Length; i += 3)
        {
            flipped[i] = triangles[i + 2];
            flipped[i + 1] = triangles[i + 1];
            flipped[i + 2] = triangles[i];
        }

        var shell = new Mesh { name = name + "_Outline" };
        shell.vertices = pushed;
        shell.triangles = flipped;
        shell.RecalculateNormals();
        shell.RecalculateBounds();
        return shell;
    }

    /// <summary>Flat black, unlit: the material every outline shell wears.</summary>
    public static Material OutlineMaterial(string path)
    {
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

    /// <summary>
    /// One small texture of flat colours, point filtered and uncompressed, that a generated
    /// model samples instead of carrying any painted detail.
    /// </summary>
    public static Material Palette(string palettePath, string materialPath, string templateMaterial,
                                   Color[] colours, int columns)
    {
        int size = columns * 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, colours[(y / 32) * columns + (x / 32)]);

        texture.Apply();
        System.IO.File.WriteAllBytes(palettePath, texture.EncodeToPNG());
        AssetDatabase.ImportAsset(palettePath, ImportAssetOptions.ForceUpdate);

        var importer = (TextureImporter)AssetImporter.GetAtPath(palettePath);
        importer.filterMode = FilterMode.Point;       // no bleeding between swatches
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        AssetDatabase.DeleteAsset(materialPath);
        AssetDatabase.CopyAsset(templateMaterial, materialPath);
        AssetDatabase.ImportAsset(materialPath, ImportAssetOptions.ForceUpdate);

        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(palettePath);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>
    /// A mesh under construction. Every face gets its own vertices so the shading stays flat,
    /// and every vertex points at the middle of one palette swatch.
    /// </summary>
    public class Shape
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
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

        /// <summary>
        /// A tapered column standing at a point. <paramref name="turn"/> spins the ring of
        /// vertices, which is how a hexagonal part is made to line up with the hex grid: at 30
        /// degrees a six-sided column has a flat face looking along each of the six directions a
        /// neighbouring tile lies in, instead of a corner.
        /// </summary>
        public void Column(Vector3 at, float bottom, float top, float height, int sides, int swatch, float turn = 0f)
        {
            if (height <= 0f)
                return;

            for (int i = 0; i < sides; i++)
            {
                var b1 = at + Ring(i, sides, bottom, turn);
                var b2 = at + Ring(i + 1, sides, bottom, turn);
                var t1 = at + Vector3.up * height + Ring(i, sides, top, turn);
                var t2 = at + Vector3.up * height + Ring(i + 1, sides, top, turn);
                Quad(b1, t1, t2, b2, swatch);
            }
        }

        /// <summary>A flat cap, for the cut top of a stump.</summary>
        public void Disc(Vector3 at, float radius, int sides, int swatch, float turn = 0f)
        {
            for (int i = 0; i < sides; i++)
                Triangle(at, at + Ring(i + 1, sides, radius, turn), at + Ring(i, sides, radius, turn), swatch);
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

        /// <summary>
        /// A spike from one point to another: obsidian, thorns, an arrowhead, a crystal.
        ///
        /// The base ring is built across the spike's own axis rather than in the ground plane. It
        /// used to be the latter, which is only the same thing for a spike pointing straight up:
        /// anything else got a ring lying along its own length, so a sideways spike collapsed into
        /// a flat fan and a downward one came out inside out and showed its black outline shell.
        /// </summary>
        public void Spike(Vector3 from, Vector3 to, float radius, int sides, int swatch)
        {
            var along = (to - from).normalized;
            var side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized * radius;
            // Cross(side, along), not Cross(along, side): this is the order that leaves a spike
            // pointing straight up wound exactly as it was before, which is the case that was right.
            var up = Vector3.Cross(side, along).normalized * radius;

            for (int i = 0; i < sides; i++)
            {
                var a = from + Round(side, up, i, sides);
                var b = from + Round(side, up, i + 1, sides);
                Triangle(a, to, b, swatch);
                Triangle(from, a, b, swatch);
            }
        }

        static Vector3 Round(Vector3 side, Vector3 up, int step, int sides)
        {
            float angle = step / (float)sides * Mathf.PI * 2f;
            return side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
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
                Quad(near[j], far[j], far[i], near[i], swatch);
            }

            Quad(far[3], far[2], far[1], far[0], swatch);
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

        static Vector3 Ring(float step, int sides, float radius, float turn = 0f)
        {
            float angle = step / sides * Mathf.PI * 2f + turn * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        readonly int columns;

        /// <param name="columns">How many swatches across the palette texture is.</param>
        public Shape(int columns)
        {
            this.columns = columns;
        }

        Vector2 SwatchUV(int swatch)
        {
            return new Vector2((swatch % columns + 0.5f) / columns, (swatch / columns + 0.5f) / columns);
        }
    }

}
