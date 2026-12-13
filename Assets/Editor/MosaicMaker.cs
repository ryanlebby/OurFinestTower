using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds a picture out of map tiles: one hexagon per "pixel", each painted in the style of the
/// game's own tiles by the same painter that makes the biomes.
///
/// Nothing here is a map. It is a field of tiles in an empty scene, lit by one white light straight
/// overhead and shot from directly above, so what comes out is the picture rather than a place.
///
/// Three things make it work.
///
/// The palette comes from the picture. k-means over the colour of every cell gives the handful of
/// colours that picture is actually made of, and each becomes a tile: the painter takes a colour
/// table, so a new tile is a table entry and nothing else.
///
/// The match is made against what the tiles RENDER as, not against the colours they were painted.
/// A tile is a lit, blotched, outlined object, so its colour on screen is never the colour that
/// went in. The builder paints the palette, photographs it, measures each tile, nudges the paint
/// towards where it should have landed, and photographs it again - and then matches cells against
/// those measured colours. Guessing at the light instead is how the castle came out pink.
///
/// The error each cell leaves behind is carried into its neighbours, which is what stops a sky
/// from banding into stripes when there are only twenty colours to say it in.
///
/// Run with -executeMethod MosaicMaker.Make, or tools/make-mosaic.sh:
///   -mosaicImage &lt;path&gt;      the picture, PNG or JPG, anywhere on disk
///   -mosaicWidth &lt;cells&gt;     how many tiles across, default 60
///   -mosaicColours &lt;n&gt;       how many tiles to paint, default 20
///   -mosaicDither &lt;0..1&gt;     how much error to carry, default 0.75
///   -mosaicName &lt;name&gt;       what to call the output, default "mosaic"
/// </summary>
public static class MosaicMaker
{
    const string TileFolder = "Assets/Prefabs 2.0/Map Stuff/Tiles/";

    // One folder per picture, under Assets rather than beside the map tiles: a mosaic that has
    // been saved as a scene owns its tiles, and they have to stay where the scene can find them.
    const string MosaicRoot = "Assets/Mosaics/";
    static string MosaicFolder = MosaicRoot;
    const string MeshAsset = TileFolder + "Fbx_MapTile.fbx";
    const string TemplatePrefab = TileFolder + "Prefab_MapTile_Grass.prefab";
    const string Out = "Logs/Art/";

    // The grid the whole game is laid out on: columns 2.25 apart, rows 1.299, and a cell only
    // where the two are both even or both odd. Neighbouring cells are 2.598 apart.
    const float ColumnStep = 2.25f;
    const float RowStep = 1.2990381f;

    public static void Make()
    {
        string path = Arg("-mosaicImage", null);
        int across = (int)Number(Arg("-mosaicWidth", "60"));
        int wanted = (int)Number(Arg("-mosaicColours", "20"));
        float dither = Number(Arg("-mosaicDither", "0.75"));
        string name = Arg("-mosaicName", "mosaic");
        bool asScene = Arg("-mosaicScene", "false") == "true";
        MosaicFolder = MosaicRoot + name + "/";

        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            Debug.LogError("[MosaicMaker] no picture at " + (path ?? "(none given)")
                           + " - pass -mosaicImage <path>");
            Quit(1);
            return;
        }

        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshAsset);
        if (mesh == null)
        {
            Debug.LogError("[MosaicMaker] no tile mesh at " + MeshAsset);
            Quit(1);
            return;
        }

        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!source.LoadImage(File.ReadAllBytes(path)))
        {
            Debug.LogError("[MosaicMaker] could not read " + path + " as an image");
            Quit(1);
            return;
        }

        // The field's shape follows the picture's. A column is 2.25 wide and a row of cells in one
        // column is 2.598 tall, so the two counts are not the same number for a square picture.
        float aspect = source.width / (float)source.height;
        int down = Mathf.Max(1, Mathf.RoundToInt(across * ColumnStep / (2f * RowStep * aspect)));

        // Every cell is a real object in a real scene, so a grid asked for in a moment can take an
        // hour. Held to a field the editor builds in about a minute.
        const int Most = 12000;
        if (across * down > Most)
        {
            int was = across;
            across = Mathf.Max(8, Mathf.FloorToInt(across * Mathf.Sqrt(Most / (float)(across * down))));
            down = Mathf.Max(1, Mathf.RoundToInt(across * ColumnStep / (2f * RowStep * aspect)));
            Debug.LogWarning("[MosaicMaker] " + was + " across would be more than " + Most
                             + " tiles; using " + across);
        }

        Wipe();

        var cells = Sample(source, across, down);
        Punch(cells, Number(Arg("-mosaicPunch", "0.5")));
        Debug.Log("[MosaicMaker] " + path + " is " + source.width + " by " + source.height
                  + ", laid out as " + across + " by " + down + " = " + (across * down) + " tiles");

        var palette = Quantise(cells, wanted);

        // A first palette, painted and photographed to find out what these tiles can and cannot
        // reach. Nothing is matched against it: it is a probe.
        var materials = Paint(mesh, palette, name);
        var rendered = Measure(mesh, materials, palette.Length, name + "-palette-0");

        Color floor, ceiling;
        Reach(palette, rendered, out floor, out ceiling);
        Debug.Log("[MosaicMaker] the tiles reach " + Bytes(floor) + " to " + Bytes(ceiling) + " of 255");
        Compress(cells, floor, ceiling);

        // Now a palette for the picture as the tiles can tell it, and two passes of paint,
        // photograph and correct to land each colour where it was asked for.
        palette = Quantise(cells, wanted);
        for (int pass = 1; pass <= 2; pass++)
        {
            materials = Paint(mesh, palette, name);
            rendered = Measure(mesh, materials, palette.Length, name + "-palette-" + pass);
            Debug.Log("[MosaicMaker] pass " + pass + " is " + Fit(cells, rendered).ToString("0.0") + " off, of 255");

            if (pass < 2)
                for (int i = 0; i < palette.Length; i++)
                    palette[i] = Correct(palette[i], rendered[i], Target(cells, rendered, i));
        }

        var chosen = Assign(cells, rendered, across, down, dither);
        Build(mesh, materials, chosen, across, down);
        Shoot(across, down, Out + name + ".png");

        if (asScene)
            SaveAsScene(name, across, down, chosen, materials);

        Debug.Log("[MosaicMaker] done: " + name + ".png, " + palette.Length + " tiles painted");
        Quit(0);
    }

    // ------------------------------------------------------------------ the picture

    /// <summary>
    /// The colour of every cell: the average of a small grid of samples taken across the patch of
    /// picture that cell covers, so a cell is the area under it rather than one pixel of it.
    /// </summary>
    static Color[] Sample(Texture2D source, int across, int down)
    {
        // Or an odd column would read half a cell of the far side of the picture, since the
        // loaded texture repeats by default.
        source.wrapMode = TextureWrapMode.Clamp;

        var cells = new Color[across * down];
        const int Taps = 4;

        for (int row = 0; row < down; row++)
        {
            for (int column = 0; column < across; column++)
            {
                // Odd columns stand half a row higher on the grid, so they read half a row higher
                // out of the picture. Ignoring it shears every vertical edge by half a tile.
                float stagger = 0.5f * (column % 2);

                var sum = Color.black;
                for (int y = 0; y < Taps; y++)
                {
                    for (int x = 0; x < Taps; x++)
                    {
                        float u = (column + (x + 0.5f) / Taps) / across;
                        float v = (row + stagger + (y + 0.5f) / Taps) / down;
                        sum += source.GetPixelBilinear(u, v);
                    }
                }

                cells[row * across + column] = sum / (Taps * Taps);
            }
        }

        return cells;
    }

    /// <summary>
    /// Opens the picture out before it is quantised: each channel stretched so that its darkest
    /// and lightest few cells land near black and white, and the colour pushed a little further
    /// from grey.
    ///
    /// Not a filter for the sake of one. A tile carries a black line round its rim and a gap to
    /// its neighbour, so a mosaic always reads darker and flatter than what it was made from; an
    /// indoor photograph that was already dim comes out as one brown mass. Lifting the picture
    /// first is what buys back the difference between a cat and the couch it is lying on.
    /// Strength 0 leaves the picture exactly as it came.
    /// </summary>
    static void Punch(Color[] cells, float strength)
    {
        if (strength <= 0f)
            return;

        var channels = new float[3][];
        for (int c = 0; c < 3; c++)
        {
            channels[c] = new float[cells.Length];
            for (int i = 0; i < cells.Length; i++)
                channels[c][i] = cells[i][c];

            Array.Sort(channels[c]);
        }

        // The ends of each channel, a fiftieth in from either end so one blown highlight or one
        // black corner cannot set the whole scale.
        var low = new float[3];
        var high = new float[3];
        for (int c = 0; c < 3; c++)
        {
            low[c] = channels[c][Mathf.Clamp(cells.Length / 50, 0, cells.Length - 1)];
            high[c] = channels[c][Mathf.Clamp(cells.Length - 1 - cells.Length / 50, 0, cells.Length - 1)];
        }

        for (int i = 0; i < cells.Length; i++)
        {
            var was = cells[i];
            var stretched = was;
            for (int c = 0; c < 3; c++)
                if (high[c] - low[c] > 0.02f)
                    stretched[c] = Mathf.Clamp01((was[c] - low[c]) / (high[c] - low[c]));

            var opened = Color.Lerp(was, stretched, strength);
            float grey = opened.r * 0.299f + opened.g * 0.587f + opened.b * 0.114f;
            cells[i] = new Color(
                Mathf.Clamp01(Mathf.Lerp(grey, opened.r, 1f + 0.4f * strength)),
                Mathf.Clamp01(Mathf.Lerp(grey, opened.g, 1f + 0.4f * strength)),
                Mathf.Clamp01(Mathf.Lerp(grey, opened.b, 1f + 0.4f * strength)));
        }
    }

    /// <summary>
    /// The colours the picture is made of, by k-means over the cells. Seeded by taking the cell
    /// furthest from everything chosen so far, so the rare bright things in a picture - a flag, a
    /// lit window - get a tile of their own instead of being averaged into the dark.
    /// </summary>
    static Color[] Quantise(Color[] cells, int wanted)
    {
        int count = Mathf.Min(wanted, cells.Length);
        var centres = new Color[count];
        centres[0] = cells[cells.Length / 2];

        var nearest = new float[cells.Length];
        for (int i = 0; i < cells.Length; i++)
            nearest[i] = Apart(cells[i], centres[0]);

        for (int c = 1; c < count; c++)
        {
            int furthest = 0;
            for (int i = 1; i < cells.Length; i++)
                if (nearest[i] > nearest[furthest])
                    furthest = i;

            centres[c] = cells[furthest];
            for (int i = 0; i < cells.Length; i++)
                nearest[i] = Mathf.Min(nearest[i], Apart(cells[i], centres[c]));
        }

        var sum = new Color[count];
        var members = new int[count];
        for (int pass = 0; pass < 16; pass++)
        {
            Array.Clear(sum, 0, count);
            Array.Clear(members, 0, count);

            foreach (var cell in cells)
            {
                int which = Nearest(cell, centres);
                sum[which] += cell;
                members[which]++;
            }

            for (int c = 0; c < count; c++)
                if (members[c] > 0)
                    centres[c] = sum[c] / members[c];
        }

        return centres;
    }

    /// <summary>
    /// How far apart two colours look, roughly: green counts for more than red and red for more
    /// than blue, which is nearer the eye than treating the three the same.
    /// </summary>
    static float Apart(Color a, Color b)
    {
        float r = a.r - b.r, g = a.g - b.g, bl = a.b - b.b;
        return r * r * 2f + g * g * 4f + bl * bl * 3f;
    }

    static int Nearest(Color colour, Color[] among)
    {
        int best = 0;
        float closest = float.MaxValue;
        for (int i = 0; i < among.Length; i++)
        {
            float away = Apart(colour, among[i]);
            if (away < closest)
            {
                closest = away;
                best = i;
            }
        }

        return best;
    }

    // ------------------------------------------------------------------ the tiles

    /// <summary>
    /// One tile per palette colour, painted by the biome painter so a mosaic tile is the same
    /// object as a map tile - same mesh, same blotching, same black outline round the rim.
    /// </summary>
    /// <summary>
    /// Throws away the tiles painted for whatever picture came before. They are named after the
    /// run, so leaving them would only pile up folders of colours nothing uses.
    /// </summary>
    static void Wipe()
    {
        if (AssetDatabase.IsValidFolder(MosaicFolder.TrimEnd('/')))
            AssetDatabase.DeleteAsset(MosaicFolder.TrimEnd('/'));

        Directory.CreateDirectory(MosaicFolder);
        AssetDatabase.Refresh();
    }

    static Material[] Paint(Mesh mesh, Color[] palette, string name)
    {
        Directory.CreateDirectory(MosaicFolder);
        AssetDatabase.Refresh();

        var materials = new Material[palette.Length];
        for (int i = 0; i < palette.Length; i++)
        {
            var colour = palette[i];
            var biome = new BiomeTileMaker.Biome
            {
                Name = name + "_" + i.ToString("00"),
                Ground = colour,
                GroundDark = colour * 0.80f,
                Rock = colour * 0.66f,
                RockDark = colour * 0.48f,
                Fleck = colour,
                FleckChance = 0f,       // specks read as dirt on a picture, not as paint
                Spill = 0.18f,
                Roughness = 0.5f,
                // Enough grain that the tile still looks hand-painted, little enough that the
                // colour it carries is the colour it was given.
                Grain = 0.35f,
            };

            materials[i] = BiomeTileMaker.PaintInto(mesh, biome, MosaicFolder);
        }

        AssetDatabase.SaveAssets();
        return materials;
    }

    /// <summary>
    /// What one cell of each colour looks like in a field of its own kind: a patch of nine tiles
    /// per colour, photographed under the mosaic's own light, read back over exactly one cell's
    /// worth of area at the middle of the patch.
    ///
    /// A patch rather than a lone tile, and a whole cell rather than the middle of its top face,
    /// because a tile in the finished picture is never seen alone: it carries the black line round
    /// its rim and its share of the gap to the tile next door, and at the size a cell is looked at
    /// the eye adds all three together. Measuring the clean middle of a tile instead reads about a
    /// fifth brighter than the picture it ends up in, and the whole mosaic comes out muddy.
    /// </summary>
    static Color[] Measure(Mesh mesh, Material[] materials, int count, string shotName)
    {
        NewScene();

        var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefab);
        for (int i = 0; i < count; i++)
        {
            for (int column = 0; column < 3; column++)
            {
                for (int row = 0; row < 3; row++)
                {
                    int at = i * 3 + column;
                    Lay(template, materials[i], at, row * 2 + (at % 2));
                }
            }
        }

        // Equal pixels per world unit on both axes, or the box each patch is read back from is not
        // the box it was drawn in.
        const float Scale = 24f;
        float worldWidth = count * 3f * ColumnStep;
        float worldHeight = 6f * RowStep;
        var camera = Overhead((count * 3f - 1f) * ColumnStep * 0.5f, 2.5f * RowStep,
                              worldWidth, worldHeight);

        var shot = Capture(camera, Mathf.RoundToInt(worldWidth * Scale), Mathf.RoundToInt(worldHeight * Scale));
        File.WriteAllBytes(Out + shotName + ".png", shot.EncodeToPNG());

        var measured = new Color[count];
        for (int i = 0; i < count; i++)
        {
            // The middle tile of the patch, and one cell pitch around it.
            int middle = i * 3 + 1;
            float x = (middle * ColumnStep + ColumnStep * 0.5f) * Scale;
            float z = ((2 + middle % 2) * RowStep + 0.5f * RowStep) * Scale;
            int halfWide = Mathf.RoundToInt(ColumnStep * 0.5f * Scale);
            int halfTall = Mathf.RoundToInt(RowStep * Scale);

            var sum = Color.black;
            int taps = 0;
            for (int py = Mathf.RoundToInt(z) - halfTall; py <= Mathf.RoundToInt(z) + halfTall; py++)
            {
                for (int px = Mathf.RoundToInt(x) - halfWide; px <= Mathf.RoundToInt(x) + halfWide; px++)
                {
                    sum += shot.GetPixel(px, py);
                    taps++;
                }
            }

            measured[i] = sum / taps;
        }

        return measured;
    }

    /// <summary>
    /// Where palette entry i ought to land: the average of the cells that chose it. Measuring
    /// against that rather than against the paint keeps the correction honest when a colour has
    /// drifted far enough to be serving a different part of the picture.
    /// </summary>
    static Color Target(Color[] cells, Color[] rendered, int index)
    {
        var sum = Color.black;
        int members = 0;
        foreach (var cell in cells)
        {
            if (Nearest(cell, rendered) != index)
                continue;

            sum += cell;
            members++;
        }

        return members > 0 ? sum / members : rendered[index];
    }

    /// <summary>
    /// One step towards the colour this tile should have rendered as. Scaling rather than adding,
    /// because the light is a multiplier; held inside a factor of three so one dark tile cannot
    /// send the paint off into a colour nothing can reach.
    /// </summary>
    static Color Correct(Color paint, Color was, Color wanted)
    {
        return new Color(
            Mathf.Clamp01(paint.r * Mathf.Clamp(Safe(wanted.r, was.r), 0.33f, 3f)),
            Mathf.Clamp01(paint.g * Mathf.Clamp(Safe(wanted.g, was.g), 0.33f, 3f)),
            Mathf.Clamp01(paint.b * Mathf.Clamp(Safe(wanted.b, was.b), 0.33f, 3f)));
    }

    static float Safe(float wanted, float was)
    {
        return was < 0.01f ? 1f : wanted / was;
    }

    /// <summary>
    /// The darkest and the lightest a tile can be, read off the palette that has just been painted
    /// and photographed: fit a straight line through what each colour was painted and what it came
    /// out as, then ask that line what paint 0 and paint 1 would give.
    ///
    /// There is a real ceiling and a real floor. A hexagon carries a black line round its rim and
    /// a gap to the tile next door, and both are inside the area one cell is read over, so a tile
    /// painted pure white measures about 210 of 255 and never more. A bright photograph has a
    /// third of its cells above that, and if they are matched as they are, every one of them picks
    /// the same pale tile: faces, white hair and a white house all come out as one cream mass.
    /// </summary>
    static void Reach(Color[] paint, Color[] rendered, out Color floor, out Color ceiling)
    {
        floor = Color.black;
        ceiling = Color.white;

        for (int c = 0; c < 3; c++)
        {
            float n = paint.Length, sx = 0f, sy = 0f, sxx = 0f, sxy = 0f;
            for (int i = 0; i < paint.Length; i++)
            {
                float x = paint[i][c], y = rendered[i][c];
                sx += x; sy += y; sxx += x * x; sxy += x * y;
            }

            float spread = n * sxx - sx * sx;
            float slope = Mathf.Abs(spread) < 0.0001f ? 0.7f : (n * sxy - sx * sy) / spread;
            float lift = (sy - slope * sx) / n;

            floor[c] = Mathf.Clamp(lift, 0f, 0.4f);
            ceiling[c] = Mathf.Clamp(slope + lift, floor[c] + 0.25f, 1f);
        }
    }

    /// <summary>
    /// Fits the picture into the range the tiles can reach. The mosaic loses the top and the
    /// bottom of the scale either way; this spends what is left on telling one thing from another,
    /// instead of on a white that no tile can be.
    /// </summary>
    static void Compress(Color[] cells, Color floor, Color ceiling)
    {
        for (int i = 0; i < cells.Length; i++)
            cells[i] = new Color(
                floor.r + cells[i].r * (ceiling.r - floor.r),
                floor.g + cells[i].g * (ceiling.g - floor.g),
                floor.b + cells[i].b * (ceiling.b - floor.b));
    }

    static string Bytes(Color colour)
    {
        return Mathf.RoundToInt(colour.r * 255f) + "," + Mathf.RoundToInt(colour.g * 255f)
               + "," + Mathf.RoundToInt(colour.b * 255f);
    }

    /// <summary>
    /// How far every cell is from the tile it would be given, averaged, on the 0-255 scale a
    /// person reads colours in. It is the one number that says whether the palette is any good.
    /// </summary>
    static float Fit(Color[] cells, Color[] rendered)
    {
        float sum = 0f;
        foreach (var cell in cells)
        {
            var got = rendered[Nearest(cell, rendered)];
            sum += (Mathf.Abs(cell.r - got.r) + Mathf.Abs(cell.g - got.g) + Mathf.Abs(cell.b - got.b)) / 3f;
        }

        return sum / cells.Length * 255f;
    }

    // ------------------------------------------------------------------ the field

    /// <summary>
    /// Which tile goes in each cell. The difference between what a cell wanted and what its tile
    /// can give is carried into the cells next to it, so a gradient breaks up into a scatter of
    /// two colours rather than into bands.
    /// </summary>
    static int[] Assign(Color[] cells, Color[] rendered, int across, int down, float dither)
    {
        var wanted = (Color[])cells.Clone();
        var chosen = new int[cells.Length];

        for (int row = 0; row < down; row++)
        {
            for (int column = 0; column < across; column++)
            {
                int at = row * across + column;
                var asked = wanted[at];
                int pick = Nearest(asked, rendered);
                chosen[at] = pick;

                var error = (asked - rendered[pick]) * dither;
                Carry(wanted, across, down, column + 1, row, error, 0.5f);
                Carry(wanted, across, down, column, row + 1, error, 0.25f);
                Carry(wanted, across, down, column + 1, row + 1, error, 0.25f);
            }
        }

        return chosen;
    }

    static void Carry(Color[] wanted, int across, int down, int column, int row, Color error, float share)
    {
        if (column < 0 || row < 0 || column >= across || row >= down)
            return;

        int at = row * across + column;
        wanted[at] += error * share;
    }

    /// <summary>Stands every tile in its cell, in a scene with nothing else in it.</summary>
    static void Build(Mesh mesh, Material[] materials, int[] chosen, int across, int down)
    {
        NewScene();

        var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefab);
        var field = new GameObject("Mosaic");

        for (int row = 0; row < down; row++)
        {
            for (int column = 0; column < across; column++)
            {
                // Odd columns sit half a row down, which is what makes it a hex grid rather than
                // a chequerboard: in the game's doubled coordinates, column + row is always even.
                int doubledRow = row * 2 + (column % 2);
                var tile = Lay(template, materials[chosen[row * across + column]], column, doubledRow);
                tile.transform.SetParent(field.transform, true);
            }
        }
    }

    static GameObject Lay(GameObject template, Material material, int column, int doubledRow)
    {
        var tile = (GameObject)UnityEngine.Object.Instantiate(template);
        tile.name = "Cell " + column + "," + doubledRow;
        tile.transform.position = new Vector3(column * ColumnStep, 0f, doubledRow * RowStep);

        foreach (var renderer in tile.GetComponentsInChildren<MeshRenderer>())
            renderer.sharedMaterial = material;

        return tile;
    }

    // ------------------------------------------------------------------ the picture back

    /// <summary>
    /// Straight down, so the tops of the tiles are the picture and nothing is foreshortened. The
    /// shot is three pixels of image per unit of world, which puts a tile at about 70 across.
    /// </summary>
    static void Shoot(int across, int down, string path)
    {
        float worldWidth = across * ColumnStep;
        float worldHeight = down * 2f * RowStep;
        var camera = Overhead(worldWidth * 0.5f - ColumnStep * 0.5f,
                              worldHeight * 0.5f - RowStep,
                              worldWidth, worldHeight);

        // Big enough to see the brush marks on a tile, capped so a wide picture stays a file
        // rather than a problem.
        int width = Mathf.Clamp(Mathf.RoundToInt(across * 34f), 640, 4096);
        int height = Mathf.RoundToInt(width * worldHeight / worldWidth);

        Directory.CreateDirectory(Out);
        File.WriteAllBytes(path, Capture(camera, width, height).EncodeToPNG());
        Debug.Log("[MosaicMaker] wrote " + path + " at " + width + " by " + height);
    }

    /// <summary>
    /// Keeps the field as a scene of its own that the game can load, with a camera that can be
    /// flown around it, and puts that scene in the build so the player has it.
    ///
    /// The light is left pointing straight down, as it was for the shot. Angling it would look
    /// better on the sides of the tiles and would quietly undo the calibration: every colour in
    /// the picture was matched against a top face lit from directly above.
    /// </summary>
    static void SaveAsScene(string name, int across, int down, int[] chosen, Material[] palette)
    {
        foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(camera.gameObject);

        // The field that was photographed is thrown away and kept as data instead: one byte a
        // cell, and a script that puts it together when the scene opens.
        var field = GameObject.Find("Mosaic");
        if (field != null)
            UnityEngine.Object.DestroyImmediate(field);

        var cells = new byte[chosen.Length];
        for (int i = 0; i < chosen.Length; i++)
            cells[i] = (byte)Mathf.Clamp(chosen[i], 0, 255);

        string cellPath = MosaicFolder + "cells.bytes";
        File.WriteAllBytes(cellPath, cells);
        AssetDatabase.ImportAsset(cellPath, ImportAssetOptions.ForceUpdate);

        // Where the tile's mesh sits inside its prefab - the prefab is scaled to 0.95 so that the
        // hexagons do not touch, and the mosaic has to keep that or the black lines close up.
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePrefab);
        var sample = (GameObject)UnityEngine.Object.Instantiate(template);
        sample.transform.position = Vector3.zero;
        sample.transform.rotation = Quaternion.identity;
        var filter = sample.GetComponentInChildren<MeshFilter>();

        var holder = new GameObject("Mosaic");
        var made = holder.AddComponent<MosaicField>();
        made.Across = across;
        made.Down = down;
        made.ColumnStep = ColumnStep;
        made.RowStep = RowStep;
        made.Tile = filter.sharedMesh;
        made.TileOffset = filter.transform.position;
        made.TileScale = filter.transform.lossyScale;
        made.Palette = palette;
        made.Cells = AssetDatabase.LoadAssetAtPath<TextAsset>(cellPath);
        UnityEngine.Object.DestroyImmediate(sample);

        float worldWidth = across * ColumnStep;
        float worldHeight = down * 2f * RowStep;
        var middle = new Vector3(worldWidth * 0.5f - ColumnStep * 0.5f, 0f, worldHeight * 0.5f - RowStep);

        var eye = new GameObject("Main Camera");
        eye.tag = "MainCamera";
        var view = eye.AddComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.07f, 0.08f, 0.10f);
        view.farClipPlane = 600f;

        var flyer = eye.AddComponent<MosaicViewer>();
        flyer.Centre = middle;
        flyer.Reach = Mathf.Max(worldWidth, worldHeight);
        // Far enough back that the whole picture is in frame when it opens, then it is theirs.
        flyer.Distance = Mathf.Max(worldWidth, worldHeight) * 1.15f;
        flyer.Pitch = 62f;

        string path = "Assets/Scenes/Mosaic_" + name + ".unity";
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
        AddToBuild(path);
        Debug.Log("[MosaicMaker] saved " + path + " and put it in the build");
    }

    /// <summary>Adds a scene to the build settings, after the ones already there.</summary>
    static void AddToBuild(string path)
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Any(s => s.path == path))
            return;

        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    /// <summary>
    /// An empty scene with one white light pointing straight down. The game's own light is warm
    /// and raking, which is right for a diorama and wrong here: it would tint every colour in the
    /// picture and put a shadow on one side of every tile.
    /// </summary>
    static void NewScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var sun = new GameObject("Overhead");
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = Color.white;
        light.intensity = 1f;
        light.shadows = LightShadows.None;
        sun.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.25f, 0.25f, 0.25f);
    }

    static Camera Overhead(float x, float z, float worldWidth, float worldHeight)
    {
        var holder = new GameObject("Camera");
        var camera = holder.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = worldHeight * 0.5f;
        camera.aspect = worldWidth / worldHeight;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        camera.transform.position = new Vector3(x, 40f, z);
        camera.nearClipPlane = 1f;
        camera.farClipPlane = 100f;
        return camera;
    }

    static Texture2D Capture(Camera camera, int width, int height)
    {
        var target = new RenderTexture(width, height, 24);
        camera.targetTexture = target;
        camera.Render();

        RenderTexture.active = target;
        var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        shot.Apply();

        RenderTexture.active = null;
        camera.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(target);
        return shot;
    }

    // ------------------------------------------------------------------ odds and ends

    static string Arg(string flag, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == flag)
                return args[i + 1];

        return fallback;
    }

    static float Number(string text)
    {
        float value;
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : 0f;
    }

    static void Quit(int code)
    {
        if (Application.isBatchMode)
            EditorApplication.Exit(code);
    }
}
