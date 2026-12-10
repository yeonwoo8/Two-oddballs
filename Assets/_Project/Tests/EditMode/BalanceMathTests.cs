using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class BalanceMathTests
    {
        // 한 발 10, 100에서 잠기고 60에서 풀림, 0.5초 뒤부터 초당 50 식음 → 잠기면 0.5 + 40/50 = 1.3초
        private static readonly HeatParams Heat = new HeatParams(10f, 100f, 60f, 0.5f, 50f);
        private const float Interval = 0.2f;
        private const double Tolerance = 1e-4;

        [TestCase(30, 10, 3)]
        [TestCase(31, 10, 4)]
        [TestCase(5, 10, 1)]
        [TestCase(30, 0, 0)]
        public void HitsToKill_RoundsUp(int health, int damage, int expected)
        {
            Assert.AreEqual(expected, BalanceMath.HitsToKill(health, damage));
        }

        [Test]
        public void SecondsToFire_BeforeOverheat_IsIntervalsBetweenShots()
        {
            Assert.AreEqual(0.4, BalanceMath.SecondsToFire(3, Interval, Heat), Tolerance);
        }

        [Test]
        public void SecondsToFire_AfterOverheat_IncludesLockTime()
        {
            // 10번째 발(1.8초)에 잠겨 1.3초 뒤 11번째 발
            Assert.AreEqual(3.1, BalanceMath.SecondsToFire(11, Interval, Heat), Tolerance);
        }

        [Test]
        public void ShotsToOverheat_ReturnsShotAndTime()
        {
            int shots = BalanceMath.ShotsToOverheat(Interval, Heat, out double seconds);

            Assert.AreEqual(10, shots);
            Assert.AreEqual(1.8, seconds, Tolerance);
        }

        [Test]
        public void ShotsToOverheat_NoHeat_ReturnsZero()
        {
            var noHeat = new HeatParams(0f, 100f, 60f, 0.5f, 50f);

            Assert.AreEqual(0, BalanceMath.ShotsToOverheat(Interval, noHeat, out _));
        }

        [Test]
        public void SustainedDps_WithoutHeat_EqualsBurstDps()
        {
            var noHeat = new HeatParams(0f, 100f, 60f, 0.5f, 50f);

            Assert.AreEqual(50.0, BalanceMath.SustainedDps(10, Interval, noHeat), 0.5);
        }

        [Test]
        public void SustainedDps_WithHeat_IsLowerThanBurst()
        {
            double sustained = BalanceMath.SustainedDps(10, Interval, Heat);

            Assert.Less(sustained, 50.0);
            Assert.Greater(sustained, 0.0);
        }

        [Test]
        public void SecondsToStrike_CountsWindupAndRecover()
        {
            var attack = new EnemyAttackParams(1.6f, 0.5f, 1.5f, 10);

            Assert.AreEqual(0.5, BalanceMath.SecondsToStrike(1, attack), Tolerance);
            Assert.AreEqual(4.5, BalanceMath.SecondsToStrike(3, attack), Tolerance);
        }
    }
}
