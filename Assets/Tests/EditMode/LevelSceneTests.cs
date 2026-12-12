using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// Checks a generated level scene against the layout it was built from (M-016, step 6.4).
    /// This is how the level builder is proved: not by eye, but by reading the saved scene back
    /// and asking whether every cell the layout named holds the prefab it asked for.
    /// Hand-built scenes have no layout file, so they are skipped.
    /// </summary>
    public class LevelSceneTests
    {
        const string LayoutFolder = "Assets/Levels/";
        const string SceneFolder = "Assets/Scenes/";
        const float Tolerance = 0.01f;

        static IEnumerable<string> Layouts()
        {
            if (!Directory.Exists(LayoutFolder))
                return new string[0];

            return Directory.GetFiles(LayoutFolder, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => File.Exists(SceneFolder + name + ".unity"))
                .OrderBy(name => name);
        }

        [Test]
        public void EveryLayoutHasAScene()
        {
            var missing = Directory.Exists(LayoutFolder)
                ? Directory.GetFiles(LayoutFolder, "*.json")
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(name => !File.Exists(SceneFolder + name + ".unity"))
                    .ToList()
                : new List<string>();

            Assert.IsEmpty(missing, "layouts with no built scene: run tools/build-level.sh for " + string.Join(", ", missing));
        }

        [Test]
        [TestCaseSource(nameof(Layouts))]
        public void TheSceneMatchesItsLayout(string name)
        {
            var layout = LevelLayout.FromJson(File.ReadAllText(LayoutFolder + name + ".json"));
            Assert.IsEmpty(layout.Validate(), name + ": the layout itself does not pass validation");

            EditorSceneManager.OpenScene(SceneFolder + name + ".unity", OpenSceneMode.Single);

            var placed = new Dictionary<Vector2Int, List<string>>();
            foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
                if (source == null || transform.parent != null)
                    continue;

                var cell = Cell(transform.position);
                if (!placed.ContainsKey(cell))
                    placed[cell] = new List<string>();
                placed[cell].Add(source.name);
            }

            var pathCells = LevelLayout.ParseCells(layout.path, null, "path");
            string biome = layout.BiomeOrGrass();
            var expected = new Dictionary<Vector2Int, string>();
            for (int c = 0; c <= layout.cols; c++)
                for (int r = -layout.rows; r <= layout.rows; r++)
                    if ((c + r) % 2 == 0)
                        expected[new Vector2Int(c, r)] = LevelLayout.GroundTile(biome);

            foreach (var cell in LevelLayout.ParseCells(layout.water, null, "water"))
                expected[cell] = LevelLayout.WaterTile(biome);
            foreach (var cell in LevelLayout.ParseCells(layout.snow, null, "snow"))
                expected[cell] = LevelLayout.SnowTile();
            foreach (var cell in pathCells)
                expected[cell] = LevelLayout.RoadTile(biome);

            foreach (var pair in expected)
            {
                Assert.IsTrue(placed.ContainsKey(pair.Key), name + ": nothing at cell " + pair.Key);
                Assert.Contains(pair.Value, placed[pair.Key], name + ": wrong tile at cell " + pair.Key);
            }

            // A raised cell is a stack: one cliff tile per step below the surface tile.
            var hills = layout.Hills();
            int stacked = 0;
            foreach (var hill in hills)
            {
                int cliffs = placed[hill.Key].Count(n => n == LevelLayout.CliffTile(biome));
                Assert.AreEqual(hill.Value, cliffs,
                    name + ": cell " + hill.Key + " stands " + hill.Value + " high, so it needs that many tiles under it");
                stacked += hill.Value;
            }

            foreach (var cell in LevelLayout.ParseCells(layout.forest, null, "forest"))
                Assert.Contains(LevelLayout.ScatterOn(biome, cell), placed[cell],
                    name + ": the biome's scatter is missing at " + cell);

            foreach (var cell in LevelLayout.ParseCells(layout.bases, null, "bases"))
                Assert.Contains("Prefab_TowerBase1", placed[cell], name + ": no tower base at " + cell);

            int tiles = placed.Values.SelectMany(x => x).Count(n => n.StartsWith("Prefab_MapTile"));
            Assert.AreEqual(expected.Count + stacked, tiles, name + ": the scene has tiles the layout does not describe");
        }

        [Test]
        [TestCaseSource(nameof(Layouts))]
        public void TheSceneIsWiredUpToBePlayed(string name)
        {
            var layout = LevelLayout.FromJson(File.ReadAllText(LayoutFolder + name + ".json"));
            var pathCells = LevelLayout.ParseCells(layout.path, null, "path");
            var waypointCells = LevelLayout.ParseCells(layout.waypoints, null, "waypoints");

            EditorSceneManager.OpenScene(SceneFolder + name + ".unity", OpenSceneMode.Single);

            // Every snapping object needs its grid: a prefab cannot store that reference,
            // so the builder has to write it, and without it the object throws on its first frame.
            var orphans = Object.FindObjectsByType<SnapToHexGrid>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(s => s.grid == null)
                .Select(s => s.name)
                .ToList();
            Assert.IsEmpty(orphans, name + ": " + orphans.Count + " objects have no HexGrid, starting with " +
                                    (orphans.Count > 0 ? orphans[0] : ""));

            var path = Object.FindFirstObjectByType<UnitPath>();
            Assert.IsNotNull(path, name + ": no UnitPath");
            Assert.AreEqual(waypointCells.Count, path.Waypoints.Length, name + ": wrong number of waypoints");
            for (int i = 0; i < waypointCells.Count; i++)
            {
                Assert.IsNotNull(path.Waypoints[i], name + ": waypoint " + i + " is empty");
                Assert.AreEqual(waypointCells[i], Cell(path.Waypoints[i].position), name + ": waypoint " + i + " is in the wrong place");
            }

            var castle = Object.FindFirstObjectByType<PlayerBase>();
            Assert.IsNotNull(castle, name + ": no castle");
            Assert.AreEqual(pathCells[pathCells.Count - 1], Cell(castle.transform.position),
                name + ": the castle does not stand at the end of the path");

            Assert.IsNotNull(Object.FindFirstObjectByType<GameManager>(), name + ": no GameManager");

            var spawner = Object.FindFirstObjectByType<UnitSpawner>();
            Assert.IsNotNull(spawner, name + ": no UnitSpawner");
            Assert.AreEqual(pathCells[0], Cell(spawner.transform.position),
                name + ": units would appear off the path");
            Assert.IsNotNull(Object.FindFirstObjectByType<HexGrid>(), name + ": no HexGrid");
            Assert.IsNotNull(Camera.main, name + ": no main camera");

            var bases = Object.FindObjectsByType<TowerBase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(layout.bases.Count, bases.Length, name + ": wrong number of tower bases");
        }

        [Test]
    [TestCaseSource(nameof(Layouts))]
    public void HillsStandAtTheHeightTheLayoutAsksFor(string name)
    {
        var layout = LevelLayout.FromJson(File.ReadAllText(LayoutFolder + name + ".json"));
        var hills = layout.Hills();
        if (hills.Count == 0)
            Assert.Pass(name + " has no hills");

        EditorSceneManager.OpenScene(SceneFolder + name + ".unity", OpenSceneMode.Single);
        string biome = layout.BiomeOrGrass();

        // The tile on top of a hill is whatever that cell carries: its ground, or snow where the
        // layout caps the peak, as Level_01 does with its mountains.
        var snow = new HashSet<Vector2Int>(LevelLayout.ParseCells(layout.snow, null, "snow"));
        var tops = new Dictionary<Vector2Int, float>();
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
            if (source == null || transform.parent != null)
                continue;

            var cell = Cell(transform.position);
            string wanted = snow.Contains(cell) ? LevelLayout.SnowTile() : LevelLayout.GroundTile(biome);
            if (source.name != wanted)
                continue;

            if (!tops.ContainsKey(cell) || tops[cell] < transform.position.y)
                tops[cell] = transform.position.y;
        }

        foreach (var hill in hills)
        {
            Assert.IsTrue(tops.ContainsKey(hill.Key), name + ": no ground tile on the hill at " + hill.Key);
            Assert.AreEqual(hill.Value, tops[hill.Key], Tolerance,
                name + ": the top of the hill at " + hill.Key + " is at the wrong height");
        }
    }

    static Vector2Int Cell(Vector3 position)
        {
            return new Vector2Int(
                Mathf.RoundToInt(position.x / LevelLayout.ColumnStep),
                Mathf.RoundToInt(position.z / LevelLayout.RowStep));
        }

        [Test]
        [TestCaseSource(nameof(Layouts))]
        public void EveryTileSitsExactlyOnItsCell(string name)
        {
            EditorSceneManager.OpenScene(SceneFolder + name + ".unity", OpenSceneMode.Single);

            foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
                if (source == null || transform.parent != null || !source.name.StartsWith("Prefab_MapTile"))
                    continue;

                var where = LevelLayout.WorldPosition(Cell(transform.position));
                Assert.AreEqual(where.x, transform.position.x, Tolerance, name + ": " + transform.name + " is off its cell in x");
                Assert.AreEqual(where.z, transform.position.z, Tolerance, name + ": " + transform.name + " is off its cell in z");
            }
        }
    }
}
