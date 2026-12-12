using Game.Combat;
using Game.Core;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    /// <summary>서버가 확인한 탄을 내 화면에서 언제 끝내나.</summary>
    public sealed class BoltFinishRulesTests
    {
        private const float Speed = 20f;
        private static readonly float2 Forward = new float2(0f, 1f);

        [Test]
        public void HitAhead_KeepsFlying_UntilItGetsThere()
        {
            // 1m 앞 = 20m/s로 3틱 (0.05초)
            Assert.AreEqual(3, BoltFinishRules.TicksLeft(float2.zero, Forward, new float2(0f, 1f), Speed));
        }

        [Test]
        public void PartialTick_RoundsUp()
        {
            float perTick = Speed * CombatTick.Delta;
            Assert.AreEqual(2, BoltFinishRules.TicksLeft(float2.zero, Forward, Forward * perTick * 1.2f, Speed));
        }

        [Test]
        public void AlreadyThere_OrPassed_FinishesNow()
        {
            Assert.AreEqual(0, BoltFinishRules.TicksLeft(float2.zero, Forward, float2.zero, Speed));
            Assert.AreEqual(0, BoltFinishRules.TicksLeft(new float2(0f, 5f), Forward, new float2(0f, 4f), Speed));
        }

        [Test]
        public void BadNumbers_FinishNow()
        {
            Assert.AreEqual(0, BoltFinishRules.TicksLeft(float2.zero, Forward, new float2(0f, float.NaN), Speed));
            Assert.AreEqual(0, BoltFinishRules.TicksLeft(float2.zero, Forward, Forward, 0f));
        }
    }
}
