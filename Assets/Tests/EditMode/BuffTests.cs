using NUnit.Framework;
using UnityEngine;

namespace OurFinestTower.Tests
{
    public class BuffTests
    {
        GameObject go;
        Unit unit;
        TRAIT_Buffable buffable;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("BuffTestUnit");
            unit = go.AddComponent<Unit>();
            unit.MoveSpeed = 3f;
            buffable = go.AddComponent<TRAIT_Buffable>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
        }

        static SpeedBuff MakeSpeedBuff(float increase, float duration)
        {
            var buff = ScriptableObject.CreateInstance<SpeedBuff>();
            buff.SpeedIncrease = increase;
            buff.Duration = duration;
            return buff;
        }

        [Test]
        public void SpeedBuff_AppliesForItsDuration_ThenRestoresSpeed()
        {
            var buff = MakeSpeedBuff(2f, 1f);
            buffable.AddBuff(buff.InitializeBuff(go));
            Assert.AreEqual(5f, unit.MoveSpeed, 1e-5);

            buffable.Tick(0.9f);
            Assert.AreEqual(5f, unit.MoveSpeed, 1e-5, "ended too early");
            Assert.AreEqual(1, buffable.CurrentBuffs.Count);

            buffable.Tick(0.2f);
            Assert.AreEqual(3f, unit.MoveSpeed, 1e-5, "speed not restored");
            Assert.AreEqual(0, buffable.CurrentBuffs.Count);
        }

        [Test]
        public void StackedBuffs_EachEndOnTheirOwn()
        {
            buffable.AddBuff(MakeSpeedBuff(2f, 1f).InitializeBuff(go));
            buffable.AddBuff(MakeSpeedBuff(-1f, 2f).InitializeBuff(go)); // a slow
            Assert.AreEqual(4f, unit.MoveSpeed, 1e-5);

            buffable.Tick(1.5f);
            Assert.AreEqual(2f, unit.MoveSpeed, 1e-5);
            buffable.Tick(1f);
            Assert.AreEqual(3f, unit.MoveSpeed, 1e-5);
        }

        [Test]
        public void ClearAll_EndsBuffsImmediately()
        {
            buffable.AddBuff(MakeSpeedBuff(2f, 10f).InitializeBuff(go));
            buffable.ClearAll();
            Assert.AreEqual(3f, unit.MoveSpeed, 1e-5);
            Assert.IsEmpty(buffable.CurrentBuffs);
        }
    }
}
