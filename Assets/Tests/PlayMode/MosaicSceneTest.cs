using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// The mosaic scene holds eight kilobytes of cell indices and a script that turns them into
    /// the picture when it opens. That is worth a test on its own: the scene looks fine in the
    /// editor's eyes either way, and a mosaic that fails to assemble is an empty black room.
    /// </summary>
    public class MosaicSceneTest
    {
        const string SceneName = "Mosaic_bench";

        [UnityTest]
        public IEnumerator TheMosaicSceneBuildsItselfAndCanBeFlownAround()
        {
            if (!Application.CanStreamedLevelBeLoaded(SceneName))
                Assert.Ignore(SceneName + " is not in the build; nothing to check");

            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;

            var field = Object.FindFirstObjectByType<MosaicField>();
            Assert.IsNotNull(field, "the scene has no MosaicField");
            Assert.Greater(field.Across * field.Down, 100, "the field is too small to be a picture");
            Assert.IsNotNull(field.Cells, "the field has no cells to read");
            Assert.Greater(field.Palette.Length, 1, "a picture needs more than one colour");

            // One combined mesh per colour that is actually used, each with real geometry in it.
            var pieces = field.GetComponentsInChildren<MeshRenderer>();
            Assert.Greater(pieces.Length, 1, "the field did not assemble");

            int vertices = pieces.Sum(p => p.GetComponent<MeshFilter>().sharedMesh.vertexCount);
            Assert.Greater(vertices, field.Across * field.Down * 6,
                "fewer vertices than there are corners to a hexagon per cell");

            // Every cell is a tile, so the picture should span about what the grid says it does.
            var bounds = pieces[0].bounds;
            foreach (var piece in pieces)
                bounds.Encapsulate(piece.bounds);

            Assert.That(bounds.size.x, Is.EqualTo(field.Across * field.ColumnStep).Within(field.ColumnStep * 2f),
                "the picture is not as wide as its grid");

            var viewer = Object.FindFirstObjectByType<MosaicViewer>();
            Assert.IsNotNull(viewer, "no camera to fly");

            TestScreenshots.Capture("mosaic-open.png");

            // Flying it: the camera has to actually move, and keep looking at the picture.
            var was = viewer.transform.position;
            viewer.Yaw += 55f;
            viewer.Pitch = 28f;
            viewer.Distance *= 0.45f;
            yield return null;
            yield return null;

            Assert.AreNotEqual(was, viewer.transform.position, "turning the view did not move the camera");
            TestScreenshots.Capture("mosaic-close.png");

            var toCentre = viewer.Centre - viewer.transform.position;
            Assert.Greater(Vector3.Dot(toCentre.normalized, viewer.transform.forward), 0.9f,
                "the camera is not looking at the picture it is turning around");
        }
    }
}
