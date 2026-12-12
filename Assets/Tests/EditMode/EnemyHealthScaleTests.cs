using NUnit.Framework;
using UnityEngine;

namespace OurFinestTower.Tests
{
    /// <summary>
    /// The per-level difficulty dial: how tough a level's enemies are (phase 7).
    /// A level without the setting must play exactly as it did before it existed.
    /// </summary>
    public class EnemyHealthScaleTests
    {
        GameObject unitObject;

        [TearDown]
        public void TearDown()
        {
            if (unitObject != null)
                Object.DestroyImmediate(unitObject);
        }

        Unit AUnitWith(float health)
        {
            unitObject = new GameObject("TestUnit");
            var unit = unitObject.AddComponent<Unit>();
            unit.MaxHealth = health;
            return unit;
        }

        [Test]
        public void ALevelWithoutTheSettingLeavesItsEnemiesAlone()
        {
            var level = new LevelDef();
            Assert.AreEqual(1f, level.HealthScale, 0.0001f, "an unset scale must mean 'as the prefab made them'");

            level.enemyHealthScale = 1f;
            Assert.AreEqual(1f, level.HealthScale, 0.0001f);
        }

        [Test]
        public void TheShippedLevelsAreSensible()
        {
            var catalog = LevelCatalog.Load();

            foreach (var level in catalog.levels)
            {
                Assert.GreaterOrEqual(level.HealthScale, 1f, level.id + ": enemies weaker than their prefabs");
                Assert.LessOrEqual(level.HealthScale, 5f, level.id + ": enemies absurdly tough");
            }

            Assert.AreEqual(1f, catalog.levels[0].HealthScale, 0.0001f, "the first level should play straight");
        }

        [Test]
        public void ScalingAUnitTwiceDoesNotCompound()
        {
            var unit = AUnitWith(20f);

            unit.ApplyHealthScale(2f);
            Assert.AreEqual(40f, unit.MaxHealth, 0.0001f);
            Assert.AreEqual(40f, unit.Health, 0.0001f, "a scaled unit should arrive at full health");

            // A pooled unit is scaled again every time it is sent out.
            unit.ApplyHealthScale(2f);
            Assert.AreEqual(40f, unit.MaxHealth, 0.0001f, "the scale compounded on a reused unit");

            unit.ApplyHealthScale(1f);
            Assert.AreEqual(20f, unit.MaxHealth, 0.0001f, "the prefab's own health was lost");
        }

        [Test]
        public void ADamagedUnitComesBackAtFullHealthForItsNewLevel()
        {
            var unit = AUnitWith(20f);
            unit.ApplyHealthScale(1f);
            unit.Health = 3f;

            unit.ApplyHealthScale(1.5f);

            Assert.AreEqual(30f, unit.MaxHealth, 0.0001f);
            Assert.AreEqual(30f, unit.Health, 0.0001f, "a reused unit kept the damage from its last life");
        }

        [Test]
        public void AScaleOfZeroOrLessIsIgnored()
        {
            var unit = AUnitWith(20f);

            unit.ApplyHealthScale(0f);
            Assert.AreEqual(20f, unit.MaxHealth, 0.0001f);

            unit.ApplyHealthScale(-3f);
            Assert.AreEqual(20f, unit.MaxHealth, 0.0001f);
        }

        [Test]
        public void TheRampLeavesTheFirstHalfOfALevelAlone()
        {
            for (int wave = 1; wave <= 4; wave++)
                Assert.AreEqual(1f, UnitSpawner.HealthScaleFor(wave, 8, 2f), 0.0001f,
                    "wave " + wave + " of 8 should be at prefab strength");

            Assert.Greater(UnitSpawner.HealthScaleFor(5, 8, 2f), 1f, "the ramp should start after half way");
            Assert.AreEqual(2f, UnitSpawner.HealthScaleFor(8, 8, 2f), 0.0001f, "the last wave should be at full strength");
        }

        [Test]
        public void TheRampOnlyEverClimbs()
        {
            float previous = 0f;
            for (int wave = 1; wave <= 8; wave++)
            {
                float now = UnitSpawner.HealthScaleFor(wave, 8, 2f);
                Assert.GreaterOrEqual(now, previous, "wave " + wave + " was easier than the one before it");
                previous = now;
            }
        }

        [Test]
        public void ALevelWithNoScaleNeverRamps()
        {
            for (int wave = 1; wave <= 8; wave++)
                Assert.AreEqual(1f, UnitSpawner.HealthScaleFor(wave, 8, 1f), 0.0001f);
        }
    }
}
