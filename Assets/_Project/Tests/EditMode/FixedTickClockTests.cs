using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class FixedTickClockTests
    {
        private const int TickRate = 60;

        [Test]
        public void Advance_OneSecond_ProducesTickRateTicks()
        {
            var clock = new FixedTickClock(TickRate, maxTicksPerAdvance: 1000);

            int ticks = clock.Advance(1.0);

            Assert.AreEqual(TickRate, ticks);
            Assert.AreEqual(TickRate, clock.CurrentTick);
        }

        [Test]
        public void Advance_PartialFrames_AccumulateUntilTick()
        {
            var clock = new FixedTickClock(TickRate);
            double halfTick = 0.5 / TickRate;

            Assert.AreEqual(0, clock.Advance(halfTick));
            Assert.AreEqual(1, clock.Advance(halfTick));
            Assert.AreEqual(1, clock.CurrentTick);
        }

        [Test]
        public void Advance_DifferentFrameSplits_SameTotalTicks()
        {
            // 프레임 속도가 달라도 같은 시간이 흐르면 같은 틱 수 → 결정적 시뮬레이션의 전제
            var at30Fps = new FixedTickClock(TickRate);
            var at144Fps = new FixedTickClock(TickRate);

            for (int i = 0; i < 30 * 3; i++) at30Fps.Advance(1.0 / 30);
            for (int i = 0; i < 144 * 3; i++) at144Fps.Advance(1.0 / 144);

            Assert.AreEqual(TickRate * 3, at30Fps.CurrentTick);
            Assert.AreEqual(at30Fps.CurrentTick, at144Fps.CurrentTick);
        }

        [Test]
        public void Advance_LongStall_ClampsToMaxTicks()
        {
            var clock = new FixedTickClock(TickRate, maxTicksPerAdvance: 8);

            int ticks = clock.Advance(5.0);

            Assert.AreEqual(8, ticks);
            Assert.AreEqual(0, clock.Advance(0), "버린 시간은 다음 Advance로 넘어가지 않는다");
        }

        [Test]
        public void TickAndSeconds_RoundTrip()
        {
            var clock = new FixedTickClock(TickRate);

            Assert.AreEqual(2.5, clock.TickToSeconds(150), 1e-9);
            Assert.AreEqual(150, clock.SecondsToTick(clock.TickToSeconds(150)));
        }

        [Test]
        public void Constructor_InvalidTickRate_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedTickClock(0));
        }
    }
}
