using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A map written as text: which hex holds what. Cells are "column,row" in the hex grid's
/// doubled coordinates, where column + row is always even. Neighbours are (c, r+2) north,
/// (c+1, r+1) north-east, (c+1, r-1) south-east, and so on. Everything inside the map that
/// is not listed is the biome's ground; the path is its road.
/// Used by Assets/Editor/LevelBuilder.cs to generate a scene; see Assets/Levels/.
/// </summary>
[Serializable]
public class LevelLayout
{
    /// <summary>Distance between hex centres: 2.25 across, 1.299 up, as Level_01 uses.</summary>
    public const float ColumnStep = 2.25f;
    public const float RowStep = 1.2990381f;

    public string name = "";

    /// <summary>
    /// Which set of art the map is built from: grass (the 2018 look), desert, ash or swamp.
    /// It decides the ground tile, the road, the colour of the water and what grows on the
    /// cells listed in forest - cacti and boulders in a desert, reeds and stumps in a swamp.
    /// Empty means grass.
    /// </summary>
    public string biome = "";

    public static readonly string[] Biomes = { "grass", "desert", "ash", "swamp" };

    /// <summary>The biome, lower case, with the empty default filled in.</summary>
    public string BiomeOrGrass()
    {
        return string.IsNullOrEmpty(biome) ? "grass" : biome.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Which prefabs a biome is made of, by name. It lives here rather than in the level builder
    /// because the tests read it too: one table, so a scene cannot disagree with its layout.
    /// </summary>
    public static string GroundTile(string biome)
    {
        switch (biome)
        {
            case "desert": return "Prefab_MapTile_Desert";
            case "ash": return "Prefab_MapTile_Ash";
            case "swamp": return "Prefab_MapTile_Swamp";
            default: return "Prefab_MapTile_Grass";
        }
    }

    public static string RoadTile(string biome)
    {
        switch (biome)
        {
            case "desert": return "Prefab_MapTile_DesertRoad";
            case "ash": return "Prefab_MapTile_AshRoad";
            case "swamp": return "Prefab_MapTile_SwampRoad";
            default: return "Prefab_MapTile_Dirt";
        }
    }

    public static string WaterTile(string biome)
    {
        switch (biome)
        {
            case "desert": return "Prefab_MapTile_Water_Desert";
            case "ash": return "Prefab_MapTile_Water_Ash";
            case "swamp": return "Prefab_MapTile_Water_Swamp";
            default: return "Prefab_MapTile_Water";
        }
    }

    /// <summary>What the stack under a raised tile is built from.</summary>
    public static string CliffTile(string biome)
    {
        switch (biome)
        {
            case "desert": return "Prefab_MapTile_DesertCliff";
            case "ash": return "Prefab_MapTile_AshCliff";
            case "swamp": return "Prefab_MapTile_SwampCliff";
            default: return "Prefab_MapTile_Dirt";   // what Level_01 builds its hills from
        }
    }

    public static string SnowTile()
    {
        return "Prefab_MapTile_Snow";
    }

    /// <summary>What grows on the cells the layout calls forest, in this biome.</summary>
    public static string[] Scatter(string biome)
    {
        switch (biome)
        {
            case "desert": return new[] { "Prefab_Doodad_Cacti", "Prefab_Doodad_DesertRocks" };
            case "ash": return new[] { "Prefab_Doodad_BurntTrunks", "Prefab_Doodad_Obsidian" };
            case "swamp": return new[] { "Prefab_Doodad_Reeds", "Prefab_Doodad_Stumps" };
            default: return new[] { "Prefab_Forest" };
        }
    }

    /// <summary>
    /// Which of them stands on one cell. The cell decides, so a map mixes its biome's scatter in
    /// a fixed pattern rather than a different one every time it is built.
    /// </summary>
    public static string ScatterOn(string biome, Vector2Int cell)
    {
        var choices = Scatter(biome);

        // The low bits are useless here: on this grid column + row is always even, so any sum or
        // xor of odd multiples keeps that parity and every cell picks the same one. The shifts
        // bring the high bits down, which do vary.
        int hash = (cell.x * 73856093) ^ (cell.y * 19349663);
        hash = (hash ^ (hash >> 16)) * 0x45d9f3b;
        hash = hash ^ (hash >> 16);
        return choices[(hash & 0x7fffffff) % choices.Length];
    }

    /// <summary>The map covers columns 0..cols and rows -rows..rows.</summary>
    public int cols = 12;
    public int rows = 10;

    /// <summary>The walked route, spawn first and castle last. Each cell must touch the one before it.</summary>
    public List<string> path = new List<string>();

    /// <summary>Hexes that units walk to, in order. The first is where they appear.</summary>
    public List<string> waypoints = new List<string>();

    /// <summary>
    /// Cells that stand above the ground, written "column,row=height" with a height of 1 to 4.
    /// A raised cell is a stack, the way the hand-built Level_01 does it: the biome's cliff tile
    /// at every step from the ground up, and the cell's own tile on top. The road and the tower
    /// bases stay on the ground, so hills are scenery and nothing has to walk up them.
    /// </summary>
    public List<string> hills = new List<string>();

    public const int MaxHeight = 4;

    public List<string> water = new List<string>();
    public List<string> forest = new List<string>();
    public List<string> snow = new List<string>();

    /// <summary>Where towers can be built. None may sit on the path.</summary>
    public List<string> bases = new List<string>();

    public static LevelLayout FromJson(string json)
    {
        return JsonUtility.FromJson<LevelLayout>(json);
    }

    /// <summary>Turns "3,-5" into a cell. Returns false for anything else.</summary>
    public static bool TryParseCell(string text, out Vector2Int cell)
    {
        cell = default(Vector2Int);
        if (string.IsNullOrEmpty(text))
            return false;

        var parts = text.Split(',');
        int c, r;
        if (parts.Length != 2 || !int.TryParse(parts[0].Trim(), out c) || !int.TryParse(parts[1].Trim(), out r))
            return false;

        cell = new Vector2Int(c, r);
        return true;
    }

    public static List<Vector2Int> ParseCells(List<string> cells, List<string> problems, string what)
    {
        var parsed = new List<Vector2Int>();
        if (cells == null)
            return parsed;

        foreach (var text in cells)
        {
            Vector2Int cell;
            if (!TryParseCell(text, out cell))
            {
                if (problems != null)
                    problems.Add(what + ": '" + text + "' is not a cell like \"3,-5\"");
                continue;
            }
            parsed.Add(cell);
        }
        return parsed;
    }

    /// <summary>Turns "3,-5=2" into a cell and a height. Returns false for anything else.</summary>
    public static bool TryParseHill(string text, out Vector2Int cell, out int height)
    {
        cell = default(Vector2Int);
        height = 0;
        if (string.IsNullOrEmpty(text))
            return false;

        var halves = text.Split('=');
        return halves.Length == 2
            && TryParseCell(halves[0], out cell)
            && int.TryParse(halves[1].Trim(), out height);
    }

    /// <summary>How high each raised cell stands. Cells that are not listed are on the ground.</summary>
    public Dictionary<Vector2Int, int> Hills()
    {
        var heights = new Dictionary<Vector2Int, int>();
        if (hills == null)
            return heights;

        foreach (var text in hills)
        {
            Vector2Int cell;
            int height;
            if (TryParseHill(text, out cell, out height))
                heights[cell] = height;
        }
        return heights;
    }

    /// <summary>How high one cell stands: 0 unless the layout raised it.</summary>
    public int HeightAt(Vector2Int cell)
    {
        int height;
        return Hills().TryGetValue(cell, out height) ? height : 0;
    }

    /// <summary>Where a hex sits in the world, at ground level.</summary>
    public static Vector3 WorldPosition(Vector2Int cell)
    {
        return new Vector3(cell.x * ColumnStep, 0f, cell.y * RowStep);
    }

    public static bool AreNeighbours(Vector2Int a, Vector2Int b)
    {
        int dc = Mathf.Abs(a.x - b.x), dr = Mathf.Abs(a.y - b.y);
        return (dc == 0 && dr == 2) || (dc == 1 && dr == 1);
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x <= cols && Mathf.Abs(cell.y) <= rows && (cell.x + cell.y) % 2 == 0;
    }

    /// <summary>Returns a list of problems (empty if the layout can be built).</summary>
    public List<string> Validate()
    {
        var problems = new List<string>();

        if (string.IsNullOrEmpty(name)) problems.Add("no name");
        if (cols < 2 || rows < 2) problems.Add("the map is too small");
        if (System.Array.IndexOf(Biomes, BiomeOrGrass()) < 0)
            problems.Add("biome: '" + biome + "' is not one of " + string.Join(", ", Biomes));

        var pathCells = ParseCells(path, problems, "path");
        if (pathCells.Count < 2)
        {
            problems.Add("the path needs at least two cells");
            return problems;
        }

        for (int i = 0; i < pathCells.Count; i++)
        {
            if (!IsInside(pathCells[i]))
                problems.Add("path: " + path[i] + " is outside the map (or not a hex: column + row must be even)");
            if (i > 0 && !AreNeighbours(pathCells[i - 1], pathCells[i]))
                problems.Add("path: " + path[i - 1] + " and " + path[i] + " do not touch");
        }

        var waypointCells = ParseCells(waypoints, problems, "waypoints");
        if (waypointCells.Count < 2)
            problems.Add("the path needs at least two waypoints (where units appear, and the castle)");
        foreach (var cell in waypointCells)
            if (!pathCells.Contains(cell))
                problems.Add("waypoints: " + cell.x + "," + cell.y + " is not on the path");

        var baseCells = ParseCells(bases, problems, "bases");
        if (baseCells.Count < 6)
            problems.Add("fewer than 6 tower bases");
        foreach (var cell in baseCells)
        {
            if (!IsInside(cell))
                problems.Add("bases: " + cell.x + "," + cell.y + " is outside the map");
            if (pathCells.Contains(cell))
                problems.Add("bases: " + cell.x + "," + cell.y + " sits on the path");
        }

        var raised = new HashSet<Vector2Int>();
        if (hills != null)
        {
            foreach (var text in hills)
            {
                Vector2Int cell;
                int height;
                if (!TryParseHill(text, out cell, out height))
                {
                    problems.Add("hills: '" + text + "' is not a cell and height like \"3,-5=2\"");
                    continue;
                }

                if (!IsInside(cell))
                    problems.Add("hills: " + cell.x + "," + cell.y + " is outside the map");
                if (height < 1 || height > MaxHeight)
                    problems.Add("hills: " + text + " must stand 1 to " + MaxHeight + " high");
                if (!raised.Add(cell))
                    problems.Add("hills: " + cell.x + "," + cell.y + " is raised twice");

                // The road and the bases stay flat: units walk the path at one height, and a
                // tower snaps to the grid, which has no idea the ground went up.
                if (pathCells.Contains(cell))
                    problems.Add("hills: " + cell.x + "," + cell.y + " sits on the path");
                if (baseCells.Contains(cell))
                    problems.Add("hills: " + cell.x + "," + cell.y + " sits on a tower base");
                if (ParseCells(water, null, "water").Contains(cell))
                    problems.Add("hills: " + cell.x + "," + cell.y + " sits on water");
            }
        }

        foreach (var list in new[] { water, forest, snow })
            foreach (var cell in ParseCells(list, problems, "decor"))
                if (pathCells.Contains(cell))
                    problems.Add("decor: " + cell.x + "," + cell.y + " sits on the path");

        return problems;
    }
}
