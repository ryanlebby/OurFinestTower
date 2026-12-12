using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>The text map format and its checks (M-016).</summary>
    public class LevelLayoutTests
    {
        static LevelLayout Tiny()
        {
            return LevelLayout.FromJson(
                "{\"name\":\"T\",\"cols\":6,\"rows\":4," +
                "\"path\":[\"0,0\",\"1,1\",\"2,0\",\"3,1\"]," +
                "\"waypoints\":[\"0,0\",\"3,1\"]," +
                "\"bases\":[\"2,2\",\"4,0\",\"1,-1\",\"3,-1\",\"5,1\",\"0,2\"]}");
        }

        [Test]
        public void ParsesCellsAndPlacesThemOnTheGrid()
        {
            Vector2Int cell;
            Assert.IsTrue(LevelLayout.TryParseCell("3,-5", out cell));
            Assert.AreEqual(new Vector2Int(3, -5), cell);
            Assert.IsTrue(LevelLayout.TryParseCell(" 2 , 4 ", out cell));
            Assert.IsFalse(LevelLayout.TryParseCell("3", out cell));
            Assert.IsFalse(LevelLayout.TryParseCell("a,b", out cell));
            Assert.IsFalse(LevelLayout.TryParseCell("", out cell));

            var at = LevelLayout.WorldPosition(new Vector2Int(2, -4));
            Assert.AreEqual(2 * LevelLayout.ColumnStep, at.x, 0.001f);
            Assert.AreEqual(-4 * LevelLayout.RowStep, at.z, 0.001f);
            Assert.AreEqual(0f, at.y, 0.001f);

            // Neighbours are two rows up or down, or one across and one up.
            var middle = new Vector2Int(4, 0);
            Assert.IsTrue(LevelLayout.AreNeighbours(middle, new Vector2Int(4, 2)));
            Assert.IsTrue(LevelLayout.AreNeighbours(middle, new Vector2Int(5, 1)));
            Assert.IsTrue(LevelLayout.AreNeighbours(middle, new Vector2Int(3, -1)));
            Assert.IsFalse(LevelLayout.AreNeighbours(middle, new Vector2Int(6, 0)));
            Assert.IsFalse(LevelLayout.AreNeighbours(middle, middle));
        }

        [Test]
        public void AValidLayoutHasNoProblems()
        {
            Assert.IsEmpty(Tiny().Validate());
        }

        [Test]
        public void ValidationCatchesABrokenPath()
        {
            var jumped = Tiny();
            jumped.path = new System.Collections.Generic.List<string> { "0,0", "4,0" };
            Assert.That(jumped.Validate().Any(p => p.Contains("do not touch")), "a jump in the path went unnoticed");

            var offMap = Tiny();
            offMap.path = new System.Collections.Generic.List<string> { "0,0", "1,1", "99,1" };
            Assert.That(offMap.Validate().Any(p => p.Contains("outside the map")));

            var offGrid = Tiny();
            offGrid.path = new System.Collections.Generic.List<string> { "0,0", "1,0" };
            Assert.That(offGrid.Validate().Any(p => p.Contains("column + row must be even")));

            var stub = Tiny();
            stub.path = new System.Collections.Generic.List<string> { "0,0" };
            Assert.That(stub.Validate().Any(p => p.Contains("at least two cells")));
        }

        [Test]
        public void ValidationCatchesBasesAndWaypointsInTheWrongPlace()
        {
            var onPath = Tiny();
            onPath.bases.Add("1,1");
            Assert.That(onPath.Validate().Any(p => p.Contains("sits on the path")), "a base was allowed on the road");

            var tooFew = Tiny();
            tooFew.bases = new System.Collections.Generic.List<string> { "2,2" };
            Assert.That(tooFew.Validate().Any(p => p.Contains("fewer than 6 tower bases")));

            var strayWaypoint = Tiny();
            strayWaypoint.waypoints.Add("4,2");
            Assert.That(strayWaypoint.Validate().Any(p => p.Contains("not on the path")));

            var noName = Tiny();
            noName.name = "";
            Assert.That(noName.Validate().Any(p => p.Contains("no name")));
        }

        [Test]
        public void TheShippedLayoutsAreValid()
        {
            foreach (var path in System.IO.Directory.GetFiles("Assets/Levels", "*.json"))
            {
                var layout = LevelLayout.FromJson(System.IO.File.ReadAllText(path));
                var problems = layout.Validate();
                Assert.IsEmpty(problems, path + ": " + string.Join("; ", problems));
            }
        }
    }
}
