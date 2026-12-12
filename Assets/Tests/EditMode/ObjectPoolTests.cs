using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// The object pools (M-008). Units and projectiles are reused rather than created and
    /// destroyed, so the rule that matters is that nothing active is ever handed out twice.
    /// </summary>
    public class ObjectPoolTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var g in made)
                if (g != null)
                    Object.DestroyImmediate(g);
            made.Clear();
        }

        GameObject Spare(string name)
        {
            var g = new GameObject(name);
            g.SetActive(false);
            made.Add(g);
            return g;
        }

        [Test]
        public void AnEmptyPoolHasNothingToGive()
        {
            var pool = new PoolList();

            Assert.AreEqual(0, pool.Count);
            Assert.IsNull(pool.GetNextAvailable());
        }

        [Test]
        public void AnObjectInUseIsNotHandedOutAgain()
        {
            var pool = new PoolList();
            var first = Spare("first");
            var second = Spare("second");
            pool.Add(first);
            pool.Add(second);

            var taken = pool.GetNextAvailable();
            Assert.AreSame(first, taken, "the pool skipped the first spare object");

            taken.SetActive(true);
            Assert.AreSame(second, pool.GetNextAvailable(), "an object already in use was handed out again");

            second.SetActive(true);
            Assert.IsNull(pool.GetNextAvailable(), "the pool handed something out with nothing free");
        }

        [Test]
        public void AnObjectComesBackWhenItIsFinishedWith()
        {
            var pool = new PoolList();
            var only = Spare("only");
            pool.Add(only);

            only.SetActive(true);
            Assert.IsNull(pool.GetNextAvailable());

            only.SetActive(false);
            Assert.AreSame(only, pool.GetNextAvailable(), "a finished object was not reused");
        }

        [Test]
        public void AddingAndRemovingChangesWhatIsInThePool()
        {
            var pool = new PoolList();
            var one = Spare("one");
            pool.Add(one);
            Assert.AreEqual(1, pool.Count);
            Assert.Contains(one, pool.Items, "Items should show everything in the pool");

            pool.Remove(one);
            Assert.AreEqual(0, pool.Count);
            Assert.IsNull(pool.GetNextAvailable());

            pool.Add(Spare("two"));
            pool.Add(Spare("three"));
            pool.Clear();
            Assert.AreEqual(0, pool.Count, "Clear left something behind");
        }

        [Test]
        public void TheUnitPoolOnlyReusesAUnitOfTheSameKind()
        {
            var pool = new UnitPool();
            var yellow = Spare("yellow");
            yellow.AddComponent<Unit>().Name = "HumanoidYellow";
            var purple = Spare("purple");
            purple.AddComponent<Unit>().Name = "HumanoidPurple";
            pool.Add(yellow);
            pool.Add(purple);

            Assert.AreSame(yellow, pool.GetByName("HumanoidYellow"));
            Assert.AreSame(purple, pool.GetByName("HumanoidPurple"));
            Assert.IsNull(pool.GetByName("Sphere"), "the pool returned a unit of the wrong kind");

            yellow.SetActive(true);
            Assert.IsNull(pool.GetByName("HumanoidYellow"), "a unit already on the field was reused");
        }

        [Test]
        public void TheDictionaryPoolKeepsOneObjectPerKey()
        {
            var pool = new PoolDict();
            var arrow = Spare("arrow");
            pool.Add("Arrow", arrow);

            Assert.AreEqual(1, pool.Count);
            Assert.AreSame(arrow, pool.GetObject("Arrow"));

            pool.Remove("Arrow");
            Assert.AreEqual(0, pool.Count);

            pool.Add("Arrow", arrow);
            pool.Clear();
            Assert.AreEqual(0, pool.Count);
        }
    }
}
