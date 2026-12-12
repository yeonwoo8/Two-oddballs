using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class ChargeRulesTests
    {
        private static readonly ChargeParams P = new ChargeParams(
            windupSeconds: 1.2f, speed: 12f, maxDistance: 14f, minRange: 4f, maxRange: 12f, minPath: 4f, stunSeconds: 2f, cooldownSeconds: 6f);
        private static readonly float2 Right = new float2(1f, 0f);
        private const float Body = 0.9f;

        private static ChargePath Open(float length = 14f) => new ChargePath(float2.zero, Right, length, false);

        private static ChargeState Charging(ChargePath path, double windupAt = 10)
        {
            var s = new ChargeState();
            ChargeRules.StartWindup(ref s, windupAt, path, P);
            Assert.AreEqual(ChargeEvent.ChargeStarted, ChargeRules.Tick(ref s, windupAt + 1.21, P));
            return s;
        }

        // ── 정면 갑옷 ──
        [TestCase(0f, true)]
        [TestCase(59f, true)]
        [TestCase(-59f, true)]
        [TestCase(61f, false)]
        [TestCase(180f, false)]
        public void Armor_FrontArc(float degrees, bool front)
        {
            math.sincos(math.radians(degrees), out float sin, out float cos);
            var center = new float2(3f, -2f);
            Assert.AreEqual(front, FrontArmorRules.IsFront(Right, center, center + new float2(cos, sin) * Body, 60f));
        }

        [Test]
        public void Armor_NoneWhenAngleZero() => Assert.IsFalse(FrontArmorRules.IsFront(Right, float2.zero, Right, 0f));

        [TestCase(10, 0.7f, true, 3)]
        [TestCase(20, 0.7f, true, 6)]
        [TestCase(10, 0.7f, false, 10)]
        [TestCase(1, 0.9f, true, 1)]
        public void Armor_Damage(int damage, float reduction, bool front, int expected) =>
            Assert.AreEqual(expected, FrontArmorRules.Damage(damage, reduction, front));

        // ── 시작 조건 ──
        [TestCase(8f, 14f, true)]
        [TestCase(3f, 14f, false)]  // 너무 가까움 (근접 공격)
        [TestCase(13f, 14f, false)] // 너무 멂
        [TestCase(8f, 2f, false)]   // 바로 앞이 벽
        public void CanStart_NeedsRangeAndOpenPath(float distance, float path, bool expected) =>
            Assert.AreEqual(expected, ChargeRules.CanStart(default, 0, distance, path, P));

        [Test]
        public void CanStart_WaitsForCooldown()
        {
            ChargeState s = Charging(Open());
            ChargeRules.EndCharge(ref s, 20, false, P);
            Assert.IsFalse(ChargeRules.CanStart(s, 25.9, 8f, 14f, P));
            Assert.IsTrue(ChargeRules.CanStart(s, 26, 8f, 14f, P));
        }

        // ── 경로 ──
        [Test]
        public void Path_StopsAtWall_BodyRadiusAway()
        {
            var field = new ObstacleField(new[] { new Aabb2(new float2(8f, -1f), new float2(10f, 1f)) });
            ChargePath path = ChargeRules.PlanPath(float2.zero, Right, Body, field, 30f, P);
            Assert.IsTrue(path.EndsAtWall);
            Assert.AreEqual(8f - Body, path.Length, 1e-3f);
        }

        [Test]
        public void Path_StopsAtPlanetEdge_WithoutCrash()
        {
            ChargePath path = ChargeRules.PlanPath(new float2(20f, 0f), Right, Body, ObstacleField.Empty, 30f, P);
            Assert.IsFalse(path.EndsAtWall);
            Assert.AreEqual(10f - Body, path.Length, 1e-3f);
        }

        [Test]
        public void Path_Open_IsMaxDistance()
        {
            ChargePath path = ChargeRules.PlanPath(float2.zero, Right, Body, ObstacleField.Empty, 30f, P);
            Assert.AreEqual(14f, path.Length, 1e-3f);
            Assert.IsFalse(path.EndsAtWall);
        }

        // ── 단계 ──
        [Test]
        public void Windup_ThenCharge_StartsAtAnnouncedTime_EvenIfFrameIsLate()
        {
            var s = new ChargeState();
            ChargeRules.StartWindup(ref s, 10, Open(), P);
            Assert.AreEqual(ChargeEvent.None, ChargeRules.Tick(ref s, 11.1, P));
            Assert.AreEqual(ChargeEvent.ChargeStarted, ChargeRules.Tick(ref s, 11.5, P));
            Assert.AreEqual(0.3f * 12f, ChargeRules.TravelAt(s, 11.5, P), 1e-3f);
        }

        [Test]
        public void Travel_NeverPassesPathEnd()
        {
            ChargeState s = Charging(Open(5f));
            Assert.AreEqual(5f, ChargeRules.TravelAt(s, 100, P));
        }

        [Test]
        public void BackReaction_InterruptsWindup_OnlyThen()
        {
            var s = new ChargeState();
            Assert.IsFalse(ChargeRules.TryInterrupt(ref s, 10, true, P), "준비 중이 아님");
            ChargeRules.StartWindup(ref s, 10, Open(), P);
            Assert.IsFalse(ChargeRules.TryInterrupt(ref s, 10.5, false, P), "정면 반응");
            Assert.IsTrue(ChargeRules.TryInterrupt(ref s, 10.5, true, P));
            Assert.AreEqual(ChargePhase.Stunned, s.Phase);
            Assert.AreEqual(ChargeEvent.None, ChargeRules.Tick(ref s, 11.3, P), "끊긴 돌진이 출발함");

            s = Charging(Open());
            Assert.IsFalse(ChargeRules.TryInterrupt(ref s, 11.5, true, P), "이미 돌진 중");
        }

        [Test]
        public void Crash_Stuns_ThenCooldown()
        {
            ChargeState s = Charging(Open());
            ChargeRules.EndCharge(ref s, 12, true, P);
            Assert.AreEqual(ChargePhase.Stunned, s.Phase);
            Assert.AreEqual(ChargeEvent.None, ChargeRules.Tick(ref s, 13.9, P));
            Assert.AreEqual(ChargeEvent.Recovered, ChargeRules.Tick(ref s, 14, P));
            Assert.AreEqual(20, s.ReadyAt, 1e-6);
        }

        // ── 부딪힘 ──
        [Test]
        public void Sweep_HitsCircleOnPath_EvenInOneLongFrame()
        {
            Assert.IsTrue(ChargeRules.SweepCircle(float2.zero, new float2(10f, 0f), new float2(5f, 0.5f), 1f, out float t));
            Assert.Greater(t, 0.4f);
            Assert.Less(t, 0.5f);
        }

        [Test]
        public void Sweep_MissesWhenSidestepped() =>
            Assert.IsFalse(ChargeRules.SweepCircle(float2.zero, new float2(10f, 0f), new float2(5f, 1.5f), 1.3f, out _));

        [Test]
        public void Sweep_Overlapping_CountsOnlyWhenMovingTowards()
        {
            var center = new float2(0.5f, 0f);
            Assert.IsTrue(ChargeRules.SweepCircle(float2.zero, Right, center, 1f, out float t));
            Assert.AreEqual(0f, t);
            Assert.IsFalse(ChargeRules.SweepCircle(float2.zero, -Right, center, 1f, out _), "등 뒤의 광맥을 부숨");
        }

        [Test]
        public void ReactionCooldown_Cleared_AllowsReactionNow()
        {
            var rp = new ReactionParams(2f, 1.5f);
            ReactionMark mark = ReactionMark.None;
            ReactionRules.OnHit(ref mark, 0, 0, rp);
            Assert.AreEqual(ReactionOutcome.Reacted, ReactionRules.OnHit(ref mark, 1, 0.1, rp));
            ReactionRules.ClearCooldown(ref mark);
            ReactionRules.OnHit(ref mark, 0, 0.2, rp);
            Assert.AreEqual(ReactionOutcome.Reacted, ReactionRules.OnHit(ref mark, 1, 0.3, rp));
        }

        [Test]
        public void FirstSpawn_CountsFromLanding()
        {
            Assert.AreEqual(160, EnemySpawnRules.NextAfterLanding(0, false, true, 100, 60f));
            Assert.AreEqual(160, EnemySpawnRules.NextAfterLanding(160, true, true, 130, 60f), "머무는 동안 계속 미뤄짐");
            Assert.AreEqual(200, EnemySpawnRules.NextAfterLanding(200, false, true, 100, 60f), "이미 잡힌 대기 시간이 줄어듦");
        }
    }
}
