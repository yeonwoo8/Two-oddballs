using Game.Combat;
using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class FireRulesTests
    {
        private const float Interval = 0.12f;
        private const float Muzzle = 0.7f;
        private const double Now = 100.0;
        private static readonly FireLimits Limits = new FireLimits(
            intervalTolerance: 0.03f, originSlack: 1.5f, maxLagSeconds: 0.5f, maxFutureSeconds: 0.1f, maxCatchUpSeconds: 0.25f);
        private static readonly BoltParams Bolt = new BoltParams(speed: 20f, maxBounces: 1, lifetimeTicks: 120, radius: 0.15f);

        private static FireRejectReason Check(FireRequest r, PlayerPlace place = PlayerPlace.OnPlanet, double last = double.NegativeInfinity) =>
            FireRules.Validate(r, place, float2.zero, last, Interval, Muzzle, Now, Limits);

        private static FireRequest Shot(double time, float2 origin = default, float2 direction = default) =>
            new FireRequest(math.all(origin == 0f) ? new float2(Muzzle, 0f) : origin,
                            math.all(direction == 0f) ? new float2(1f, 0f) : direction, time);

        [Test]
        public void ValidShot_Accepted() => Assert.AreEqual(FireRejectReason.None, Check(Shot(Now)));

        [Test]
        public void InShip_Rejected() => Assert.AreEqual(FireRejectReason.NotOnPlanet, Check(Shot(Now), PlayerPlace.InShip));

        [Test]
        public void Interval_WithinTolerance_Accepted_FasterRejected()
        {
            // 간격 0.12, 허용 오차 0.03 → 0.09까지는 받는다 (클라의 서버 시각 추정이 흔들림)
            Assert.AreEqual(FireRejectReason.None, Check(Shot(Now), last: Now - 0.095));
            Assert.AreEqual(FireRejectReason.TooFast, Check(Shot(Now), last: Now - 0.08));
        }

        [Test]
        public void Origin_FarFromShooter_Rejected()
        {
            Assert.AreEqual(FireRejectReason.None, Check(Shot(Now, origin: new float2(2.1f, 0f))));        // 0.7 + 1.5 이내
            Assert.AreEqual(FireRejectReason.OriginTooFar, Check(Shot(Now, origin: new float2(2.3f, 0f))));
            Assert.AreEqual(FireRejectReason.OriginTooFar, Check(Shot(Now, origin: new float2(float.NaN, 0f))));
        }

        [Test]
        public void Direction_NotUnitOrNaN_Rejected()
        {
            Assert.AreEqual(FireRejectReason.BadDirection, Check(Shot(Now, direction: new float2(5f, 0f))));
            Assert.AreEqual(FireRejectReason.BadDirection, Check(Shot(Now, direction: new float2(float.NaN, 1f))));
        }

        [Test]
        public void FireTime_OutsideWindow_Rejected()
        {
            Assert.AreEqual(FireRejectReason.None, Check(Shot(Now + 0.05)));
            Assert.AreEqual(FireRejectReason.TimeInFuture, Check(Shot(Now + 0.2)));
            Assert.AreEqual(FireRejectReason.TimeTooOld, Check(Shot(Now - 0.6)));
            Assert.AreEqual(FireRejectReason.TimeInFuture, Check(Shot(double.NaN)));
        }

        [Test]
        public void CatchUpTicks_FloorsAndClamps()
        {
            Assert.AreEqual(0, FireRules.CatchUpTicks(Now, Now + 0.05, 0.25f));       // 미래 → 0
            Assert.AreEqual(0, FireRules.CatchUpTicks(Now, Now - 0.01, 0.25f));       // 1틱(16.7ms) 미만
            Assert.AreEqual(6, FireRules.CatchUpTicks(Now, Now - 0.1, 0.25f));        // 100ms = 6틱
            Assert.AreEqual(15, FireRules.CatchUpTicks(Now, Now - 2.0, 0.25f));       // 최대 0.25초 = 15틱
            Assert.AreEqual(0, FireRules.CatchUpTicks(Now, double.NaN, 0.25f));
        }

        [Test]
        public void LateSpawnPlusCatchUp_EqualsSpawnedOnTime_BitForBit()
        {
            // 벽에 튕기는 궤적에서: 관찰자가 6틱 늦게 받아 6틱 앞당겨도 쏜 쪽과 같은 상태
            var field = new ObstacleField(new[] { new Aabb2(new float2(3f, -10f), new float2(4f, 10f)) });
            float2 dir = math.normalize(new float2(1f, 0.3f));

            var shooter = BoltState.Spawn(float2.zero, dir, Bolt);
            FireRules.Advance(ref shooter, Bolt, field, 6);

            var observer = BoltState.Spawn(float2.zero, dir, Bolt);
            FireRules.Advance(ref observer, Bolt, field, FireRules.CatchUpTicks(Now, Now - 0.1, 0.25f));

            for (int t = 0; t < 40; t++)
            {
                Assert.AreEqual(shooter.Position, observer.Position, $"tick {t}");
                Assert.AreEqual(shooter.BouncesLeft, observer.BouncesLeft);
                BoltSimulation.Step(ref shooter, Bolt, field);
                BoltSimulation.Step(ref observer, Bolt, field);
            }
        }

        [Test]
        public void Advance_StopsWhenBoltDies()
        {
            var short1 = new BoltParams(20f, 0, lifetimeTicks: 5, radius: 0f);
            var bolt = BoltState.Spawn(float2.zero, new float2(1f, 0f), short1);
            Assert.IsFalse(FireRules.Advance(ref bolt, short1, ObstacleField.Empty, 15));
        }
    }
}
