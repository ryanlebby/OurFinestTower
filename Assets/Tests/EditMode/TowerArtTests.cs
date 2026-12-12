using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// The generated towers have a contract with the gameplay scripts, and the scripts were not
    /// changed to suit the new art. These tests are that contract written down, because every one
    /// of them fails silently in play: a missing spawn point fires arrows from the world origin, a
    /// controller with no state called "Fire" leaves the Ballista reloading forever, and a Rotator
    /// that is not there throws on the first frame of every level that has the tower in it.
    /// </summary>
    public class TowerArtTests
    {
        const string Folder = "Assets/Prefabs 2.0/Towers/Generated/";

        static GameObject Prefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
            Assert.IsNotNull(prefab, name + " has not been built - run tools/make-towers.sh");
            return prefab;
        }

        [TestCase("Prefab_Tower_Ballista_Gen", "Ballista")]
        [TestCase("Prefab_Tower_Mystic_Gen", "Mystic")]
        [TestCase("Prefab_Tower_Fire_Gen", "Fire")]
        public void EachTowerKnowsWhichTowerItIs(string prefabName, string towerName)
        {
            var tower = Prefab(prefabName).GetComponentInChildren<Tower>(true);

            Assert.IsNotNull(tower, prefabName + ": no Tower component");
            Assert.AreEqual(towerName, tower.name, prefabName + ": the catalog is looked up by this name");
            Assert.IsNotNull(Prefab(prefabName).GetComponent<SnapToHexGrid>(),
                prefabName + ": without this it never parents itself to the grid");
        }

        [TestCase("Prefab_Tower_Ballista_Gen")]
        [TestCase("Prefab_Tower_Mystic_Gen")]
        public void ATowerThatShootsHasSomewhereToShootFrom(string prefabName)
        {
            var tower = Prefab(prefabName).GetComponentInChildren<Tower>(true);

            Assert.IsNotNull(tower.ProjectileSpawnPoint, prefabName + ": no ProjectileSpawnPoint");
            Assert.IsNotNull(tower.ProjectilePrefab, prefabName + ": no projectile to fire");
            Assert.IsTrue(tower.ProjectileSpawnPoint.IsChildOf(tower.transform),
                prefabName + ": the spawn point must move with the part that aims");
        }

        [TestCase("Prefab_Tower_Ballista_Gen")]
        [TestCase("Prefab_Tower_Mystic_Gen")]
        public void ATowerFiresTheGeneratedProjectile(string prefabName)
        {
            var tower = Prefab(prefabName).GetComponentInChildren<Tower>(true);

            StringAssert.EndsWith("_Gen", tower.ProjectilePrefab.name,
                prefabName + ": still firing the 2018 projectile");
        }

        /// <summary>
        /// <see cref="Arrow"/> writes the root's rotation (LookAt, every FixedUpdate) and its scale
        /// (shrunk on impact, restored on reuse). Anything of ours that moved the root would be
        /// overwritten mid-flight or would fight the impact, so the spin has to live on a child.
        /// </summary>
        [Test]
        public void TheArrowSpinsOnAChildAndNotOnItself()
        {
            var arrow = Prefab("Prefab_Projectile_Arrow_Gen");

            Assert.IsNotNull(arrow.GetComponent<Arrow>(), "no Arrow component");
            Assert.IsNull(arrow.GetComponent<Rotate_Y>(), "the root's rotation belongs to LookAt");

            var spin = arrow.GetComponentInChildren<Rotate_Y>(true);
            Assert.IsNotNull(spin, "the arrow does not turn at all");
            Assert.AreNotSame(arrow, spin.gameObject, "the spin must be on a child");
            Assert.IsTrue(spin.Z, "an arrow turns about the way it is going, which is its local Z");
        }

        /// <summary><see cref="DarkMatter"/> finds this child by name and reddens its material.</summary>
        [Test]
        public void TheOrbHasACoreForTheScriptToRedden()
        {
            var orb = Prefab("Prefab_Projectile_DarkMatter_Gen").GetComponent<DarkMatter>();

            Assert.IsNotNull(orb, "no DarkMatter component");
            Assert.IsNotNull(orb.Core, "DarkMatter.Start dereferences Core on the first frame");
            Assert.IsNotNull(orb.Core.GetComponent<Renderer>(), "Core must have a renderer to tint");
            Assert.Greater(orb.DetonateRange, 0f, "an orb that detonates over no distance hits nothing");
        }

        [Test]
        public void TheBallistaCanPlayAStateCalledFire()
        {
            var animator = Prefab("Prefab_Tower_Ballista_Gen").GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(animator, "the Ballista has no Animator");
            Assert.AreSame(animator.gameObject, animator.GetComponent<Ballista>().gameObject,
                "Ballista.cs reads the Animator off its own object");

            var controller = animator.runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(controller, "the Ballista's Animator has no controller");

            var states = controller.layers[0].stateMachine.states.Select(s => s.state.name).ToList();
            CollectionAssert.Contains(states, "Fire", "Ballista.cs plays a state by this name");

            var firing = controller.layers[0].stateMachine.states.First(s => s.state.name == "Fire").state;
            Assert.IsNotNull(firing.motion, "the Fire state plays no clip");
            Assert.IsTrue(firing.transitions.Any(t => t.hasExitTime),
                "the Fire state never ends, so the tower would never reload");
        }

        [Test]
        public void TheFiringClipMovesTheStringAndTheBow()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "Anim_Ballista_Fire.anim");
            Assert.IsNotNull(clip, "no Fire clip - run tools/make-towers.sh");

            var moved = AnimationUtility.GetCurveBindings(clip).Select(b => b.path).Distinct().ToList();
            CollectionAssert.Contains(moved, "String", "the clip does not move the string");
            CollectionAssert.Contains(moved, "Bow", "the clip does not kick the bow back");

            // And the string has actually travelled by the time the bolt is away.
            var curve = AnimationUtility.GetEditorCurve(clip,
                EditorCurveBinding.FloatCurve("String", typeof(Transform), "m_LocalPosition.z"));
            Assert.IsNotNull(curve, "the string has no curve on its local Z");
            Assert.Greater(Mathf.Abs(curve.Evaluate(0.06f) - curve.Evaluate(0f)), 0.1f,
                "the string barely moves: the shot would not read");
        }

        [Test]
        public void TheBallistaStandHasSomethingToTurn()
        {
            var stand = Prefab("Prefab_Tower_Ballista_Gen").GetComponentInChildren<TowerStand>(true);

            Assert.IsNotNull(stand, "no TowerStand, so the base never follows the aim");
            Assert.IsNotNull(stand.Rotator, "TowerStand.Update dereferences this every frame");
        }

        [Test]
        public void TheMysticsCrystalsActuallyTurn()
        {
            var spinners = Prefab("Prefab_Tower_Mystic_Gen").GetComponentsInChildren<Rotate_Y>(true);

            Assert.IsNotEmpty(spinners, "nothing on the Mystic turns");
            // The 2018 tower carries this script on all four crystals with every axis left false,
            // which is why they have never moved. Setting one is the whole point of having it.
            Assert.IsTrue(spinners.All(s => s.X || s.Y || s.Z),
                "a Rotate_Y with no axis set does nothing at all");
        }

        [Test]
        public void TheFireTowerHasFlamesThatAnswerToIt()
        {
            var tower = Prefab("Prefab_Tower_Fire_Gen");
            var flames = tower.GetComponentsInChildren<FlameFlicker>(true);

            Assert.IsNotEmpty(flames, "the brazier has no flames");
            Assert.IsNotNull(tower.GetComponent<FireTower>(), "and nothing to light them");
        }
    }
}
