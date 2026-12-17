using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class RollRulesTests
    {
        private static readonly RollParams P = new RollParams(
            distance: 4f, duration: 0.4f, invulnerableSeconds: 0.3f, cooldown: 1f, endSpeedRatio: 0.35f);
        private const double Now = 100.0;
        private const float Tolerance = 0.05f;
        private const float MaxAge = 1f;

        [Test]
        public void Distance_TotalIsExact_AndStartsFasterThanItEnds()
        {
            Assert.AreEqual(0f, RollRules.DistanceAt(0f, P), 1e-5f);
            Assert.AreEqual(4f, RollRules.DistanceAt(0.4f, P), 1e-4f);
            Assert.AreEqual(4f, RollRules.DistanceAt(5f, P), 1e-4f, "끝난 뒤엔 더 가지 않는다");
            Assert.AreEqual(0f, RollRules.DistanceAt(-1f, P), 1e-5f);
            float first = RollRules.DistanceBetween(0f, 0.1f, P);
            float last = RollRules.DistanceBetween(0.3f, 0.4f, P);
            Assert.Greater(first, last * 2f, "처음에 확 나가고 끝에 감속");
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        [TestCase(0.07f)]
        public void Distance_SameForAnyFrameRate(float dt)
        {
            float total = 0f;
            float t = 0f;
            while (t < 0.5f)
            {
                total += RollRules.DistanceBetween(t, t + dt, P);
                t += dt;
            }
            Assert.AreEqual(4f, total, 1e-3f);
        }

        [Test]
        public void EndSpeedRatioOne_IsConstantSpeed()
        {
            var flat = new RollParams(4f, 0.4f, 0.3f, 1f, 1f);
            Assert.AreEqual(2f, RollRules.DistanceAt(0.2f, flat), 1e-4f);
        }

        [Test]
        public void ZeroDuration_GoesWholeDistance() =>
            Assert.AreEqual(4f, RollRules.DistanceAt(0f, new RollParams(4f, 0f, 0f, 1f, 0.35f)), 1e-5f);

        [Test]
        public void Rolling_And_Invulnerable_Windows()
        {
            Assert.IsTrue(RollRules.IsRolling(Now, Now, P));
            Assert.IsTrue(RollRules.IsRolling(Now, Now + 0.39, P));
            Assert.IsFalse(RollRules.IsRolling(Now, Now + 0.401, P)); // 0.4f는 double로 0.4000000059
            Assert.IsFalse(RollRules.IsRolling(Now, Now - 0.01, P));

            Assert.IsTrue(RollRules.IsInvulnerable(Now, Now + 0.29, P));
            Assert.IsFalse(RollRules.IsInvulnerable(Now, Now + 0.31, P), "끝 0.1초는 맞는다");
            Assert.IsFalse(RollRules.IsInvulnerable(Now, Now - 0.01, P));
            Assert.IsFalse(RollRules.IsInvulnerable(RollRules.Never, Now, P));
        }

        [Test]
        public void Invulnerable_NeverLongerThanRoll()
        {
            var odd = new RollParams(4f, 0.4f, 2f, 1f, 0.35f);
            Assert.IsFalse(RollRules.IsInvulnerable(Now, Now + 0.5, odd));
        }

        [Test]
        public void Cooldown_CountsFromStart_PlusDuration()
        {
            Assert.IsTrue(RollRules.CanStart(RollRules.Never, Now, P));
            Assert.IsFalse(RollRules.CanStart(Now, Now + 1.39, P));
            Assert.IsTrue(RollRules.CanStart(Now, Now + 1.4, P));
        }

        [Test]
        public void Direction_MoveThenAimThenForward()
        {
            float2 move = new float2(0f, 2f);
            float2 aim = new float2(1f, 0f);
            float2 forward = new float2(-1f, 0f);
            Assert.AreEqual(new float2(0f, 1f), RollRules.PickDirection(move, true, aim, forward));
            Assert.AreEqual(new float2(1f, 0f), RollRules.PickDirection(float2.zero, true, aim, forward));
            Assert.AreEqual(new float2(-1f, 0f), RollRules.PickDirection(float2.zero, false, aim, forward));
            Assert.AreEqual(new float2(0f, 1f), RollRules.PickDirection(float2.zero, false, float2.zero, float2.zero));
        }

        [Test]
        public void Stamp_ClockJumpedBack_RaisedToEarliest()
        {
            // 직전 시작 100, 간격 1.4 → 최소 101.4. 시계가 0.2초 뒤로 튀어 101.2로 읽힘 → 101.4로 올림
            Assert.AreEqual(101.4, RollRules.StampStartTime(101.2, 100.0, P, 0.6f), 1e-6); // float 수치라 1e-6
            // 평소엔 그대로
            Assert.AreEqual(102.0, RollRules.StampStartTime(102.0, 100.0, P, 0.6f), 1e-9);
            // 너무 크게 앞서면 직전 값이 틀렸다고 보고 지금 시각
            Assert.AreEqual(100.5, RollRules.StampStartTime(100.5, 100.0, P, 0.6f), 1e-9);
            Assert.AreEqual(5.0, RollRules.StampStartTime(5.0, RollRules.Never, P, 0.6f), 1e-9);
        }

        [Test]
        public void Validate_FirstRoll_Accepted()
        {
            Assert.AreEqual(RollRejectReason.None, Check(Now - 0.1, RollRules.Never, out double start));
            Assert.AreEqual(Now - 0.1, start, 1e-9);
        }

        [Test]
        public void Validate_TooSoon_WithinTolerance_Accepted()
        {
            Assert.AreEqual(RollRejectReason.None, Check(Now, Now - 1.36, out _));
            Assert.AreEqual(RollRejectReason.TooSoon, Check(Now, Now - 1.3, out _));
        }

        [Test]
        public void Validate_TooOld_And_NaN_Rejected()
        {
            Assert.AreEqual(RollRejectReason.TooOld, Check(Now - 1.5, RollRules.Never, out _));
            Assert.AreEqual(RollRejectReason.TooOld, Check(double.NaN, RollRules.Never, out _));
        }

        [Test]
        public void Validate_Future_ClampedToNow()
        {
            Assert.AreEqual(RollRejectReason.None, Check(Now + 0.3, RollRules.Never, out double start));
            Assert.AreEqual(Now, start, 1e-9, "클라 시계가 앞서도 무적이 늘지 않는다");
        }

        [Test]
        public void Validate_Dead_Rejected() =>
            Assert.AreEqual(RollRejectReason.Dead,
                RollRules.Validate(Now, RollRules.Never, Now, true, P, Tolerance, MaxAge, out _));

        [Test]
        public void DamageDelay_HostZero_GuestBasePlusRtt_Capped()
        {
            Assert.AreEqual(0f, RollRules.DamageDelay(true, 0.3f, 0.1f, 0.4f));
            Assert.AreEqual(0.25f, RollRules.DamageDelay(false, 0.15f, 0.1f, 0.4f), 1e-6f);
            Assert.AreEqual(0.4f, RollRules.DamageDelay(false, 0.5f, 0.1f, 0.4f), 1e-6f, "조작으로 늘릴 수 있는 폭 제한");
            Assert.AreEqual(0.1f, RollRules.DamageDelay(false, float.NaN, 0.1f, 0.4f), 1e-6f, "아직 못 잰 왕복은 0으로");
        }

        [Test]
        public void LateRoll_StillCoversEarlierStrike()
        {
            // 서버가 치는 시각 100.0에 피해를 미뤄 두고, 게스트가 99.85에 시작한 구르기가 뒤늦게 도착 → 판정 시 무적
            Assert.IsTrue(RollRules.IsInvulnerable(99.85, 100.0, P));
            Assert.IsFalse(RollRules.IsInvulnerable(99.65, 100.0, P), "0.3초 전보다 이른 시작은 무적이 끝남");
        }

        private static RollRejectReason Check(double requested, double last, out double accepted) =>
            RollRules.Validate(requested, last, Now, false, P, Tolerance, MaxAge, out accepted);
    }
}
