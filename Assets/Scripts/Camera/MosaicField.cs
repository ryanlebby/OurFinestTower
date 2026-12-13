using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A picture made of map tiles, kept as data and put together when the scene loads.
///
/// The obvious way to keep a mosaic is as what it is: one GameObject per tile. That scene came to
/// 26 MB of text for eight thousand hexagons, took a visible pause to open and would have had the
/// graphics card draw every tile separately. What a mosaic actually is, though, is one byte per
/// cell saying which tile goes there - eight kilobytes for the same picture - so that is what the
/// scene holds, and this builds the thing itself on load: one combined mesh per colour, which is
/// one draw call per colour and nothing for the scene file to carry.
/// </summary>
public class MosaicField : MonoBehaviour
{
    [Tooltip("Cells across, and rows down. A cell is a hexagon; odd columns sit half a row higher.")]
    public int Across = 1;
    public int Down = 1;

    public float ColumnStep = 2.25f;
    public float RowStep = 1.2990381f;

    [Tooltip("The map tile's own mesh, and where it sits inside its prefab.")]
    public Mesh Tile;
    public Vector3 TileOffset = Vector3.zero;
    public Vector3 TileScale = Vector3.one;

    [Tooltip("One painted tile per colour in the picture.")]
    public Material[] Palette;

    [Tooltip("One byte per cell, row by row: which palette entry stands there.")]
    public TextAsset Cells;

    void Awake()
    {
        Assemble();
    }

    public void Assemble()
    {
        if (Tile == null || Palette == null || Palette.Length == 0 || Cells == null)
        {
            Debug.LogError("[MosaicField] nothing to build: missing the tile, the palette or the cells");
            return;
        }

        var bytes = Cells.bytes;
        if (bytes.Length < Across * Down)
        {
            Debug.LogError("[MosaicField] " + bytes.Length + " cells for a field of " + (Across * Down));
            return;
        }

        var byColour = new List<CombineInstance>[Palette.Length];
        for (int i = 0; i < byColour.Length; i++)
            byColour[i] = new List<CombineInstance>();

        for (int row = 0; row < Down; row++)
        {
            for (int column = 0; column < Across; column++)
            {
                int which = bytes[row * Across + column];
                if (which >= Palette.Length)
                    continue;

                // Odd columns sit half a row higher: that is what makes it a hex grid and not a
                // chequerboard, and it is how the picture was sampled in the first place.
                float z = (row * 2 + (column % 2)) * RowStep;
                var at = new Vector3(column * ColumnStep, 0f, z) + TileOffset;

                byColour[which].Add(new CombineInstance {
                    mesh = Tile,
                    transform = Matrix4x4.TRS(at, Quaternion.identity, TileScale),
                });
            }
        }

        for (int i = 0; i < byColour.Length; i++)
        {
            if (byColour[i].Count == 0)
                continue;

            var mesh = new Mesh { name = "Mosaic colour " + i };
            // Eight thousand hexagons is far past the 65k vertices a 16-bit index can reach.
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(byColour[i].ToArray(), true, true);

            var piece = new GameObject("Colour " + i, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(transform, false);
            piece.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Palette[i];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
