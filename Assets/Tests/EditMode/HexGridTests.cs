using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// The hex grid's own arithmetic (M-008): where the slots sit, how they are linked,
    /// and which one is nearest to a point. Everything the game places on the map depends on it.
    /// </summary>
    public class HexGridTests
    {
        // The 2018 map was built at this tile size and everything since assumes it.
        const float OuterTileRadius = 1.5f;
        const float ColumnStep = 2.25f;         // one step east or west, over two columns
        const float RowStep = 1.2990381f;       // one step north-east, in z

        GameObject gridObject;
        HexGrid grid;

        [SetUp]
        public void SetUp()
        {
            gridObject = new GameObject("TestHexGrid");
            grid = gridObject.AddComponent<HexGrid>();
            grid.outerTileRadius = OuterTileRadius;
            grid.length = 9;   // reach in x
            grid.width = 5;    // reach in z
            grid.ResetGrid();
        }

        [TearDown]
        public void TearDown()
        {
            if (gridObject != null)
                Object.DestroyImmediate(gridObject);
        }

        [Test]
        public void TheGridHasASlotAtItsOwnPosition()
        {
            var slot = grid.NearestHexSlot(Vector3.zero);

            Assert.IsNotNull(slot, "the grid built no slots");
            Assert.AreEqual(0f, slot.Position.x, 0.001f);
            Assert.AreEqual(0f, slot.Position.z, 0.001f);
        }

        [Test]
        public void NeighboursAreOneHexApartInTheSixDirections()
        {
            var middle = grid.NearestHexSlot(Vector3.zero);

            Assert.AreEqual(2f * RowStep, middle.N.Position.z - middle.Position.z, 0.001f, "north");
            Assert.AreEqual(-2f * RowStep, middle.S.Position.z - middle.Position.z, 0.001f, "south");

            Assert.AreEqual(ColumnStep, middle.NE.Position.x - middle.Position.x, 0.001f, "north-east x");
            Assert.AreEqual(RowStep, middle.NE.Position.z - middle.Position.z, 0.001f, "north-east z");
            Assert.AreEqual(-ColumnStep, middle.SW.Position.x - middle.Position.x, 0.001f, "south-west x");
            Assert.AreEqual(-RowStep, middle.SW.Position.z - middle.Position.z, 0.001f, "south-west z");
        }

        [Test]
        public void EveryLinkPointsBothWays()
        {
            foreach (var slot in Reachable())
            {
                if (slot.N != null) Assert.AreSame(slot, slot.N.S, "north link is not mirrored");
                if (slot.S != null) Assert.AreSame(slot, slot.S.N, "south link is not mirrored");
                if (slot.NE != null) Assert.AreSame(slot, slot.NE.SW, "north-east link is not mirrored");
                if (slot.SW != null) Assert.AreSame(slot, slot.SW.NE, "south-west link is not mirrored");
                if (slot.NW != null) Assert.AreSame(slot, slot.NW.SE, "north-west link is not mirrored");
                if (slot.SE != null) Assert.AreSame(slot, slot.SE.NW, "south-east link is not mirrored");
            }
        }

        [Test]
        public void TheGridReachesExactlyAsFarAsItsWidthAndLength()
        {
            var slots = Reachable();

            foreach (var slot in slots)
            {
                Assert.LessOrEqual(Mathf.Abs(slot.Position.x), grid.length + 0.001f, "a slot sits beyond the length");
                Assert.LessOrEqual(Mathf.Abs(slot.Position.z), grid.width + 0.001f, "a slot sits beyond the width");
            }

            // Every lattice point inside the box should be there: the grid grows outwards
            // from the middle, so a gap would mean a whole arm of the map is missing.
            int expected = 0;
            for (int column = -20; column <= 20; column++)
                for (int row = -20; row <= 20; row++)
                    if ((column + row) % 2 == 0 &&
                        Mathf.Abs(column * ColumnStep) <= grid.length &&
                        Mathf.Abs(row * RowStep) <= grid.width)
                        expected++;

            Assert.AreEqual(expected, slots.Count, "the grid has the wrong number of slots");
        }

        [Test]
        public void TheNearestSlotIsTheOneTheObjectIsStandingOn()
        {
            var target = grid.NearestHexSlot(new Vector3(2f * ColumnStep, 0f, 2f * RowStep));

            // A nudge in any direction, short of half a hex, must not change the answer.
            foreach (var nudge in new[] { new Vector3(0.4f, 0, 0), new Vector3(-0.4f, 0, 0),
                                          new Vector3(0, 0, 0.4f), new Vector3(0, 0, -0.4f) })
            {
                var again = grid.NearestHexSlot(target.Position + nudge);
                Assert.AreSame(target, again, "a small move changed which slot is nearest");
            }

            // Height must not matter: towers and units stand at different heights.
            Assert.AreSame(target, grid.NearestHexSlot(target.Position + Vector3.up * 12f),
                "the slot changed when the point was raised");
        }

        [Test]
        public void APointOutsideTheGridStillFindsTheNearestEdgeSlot()
        {
            var far = grid.NearestHexSlot(new Vector3(500f, 0f, 500f));

            Assert.IsNotNull(far, "a point off the map found no slot at all");
            Assert.LessOrEqual(Mathf.Abs(far.Position.x), grid.length + 0.001f);
            Assert.LessOrEqual(Mathf.Abs(far.Position.z), grid.width + 0.001f);
        }

        /// <summary>Every slot that can be walked to from the middle, through the neighbour links.</summary>
        List<HexSlot> Reachable()
        {
            var found = new List<HexSlot>();
            var queue = new Queue<HexSlot>();
            var start = grid.NearestHexSlot(Vector3.zero);

            queue.Enqueue(start);
            found.Add(start);

            while (queue.Count > 0)
            {
                var slot = queue.Dequeue();
                foreach (var next in new[] { slot.N, slot.S, slot.NE, slot.NW, slot.SE, slot.SW })
                {
                    if (next == null || found.Contains(next))
                        continue;

                    found.Add(next);
                    queue.Enqueue(next);
                }
            }

            return found;
        }
    }
}
