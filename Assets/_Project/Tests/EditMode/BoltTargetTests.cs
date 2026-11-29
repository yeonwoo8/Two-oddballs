using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class TargetFieldTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void Sweep_HitsCircleSurface_WithRadiusSum()
        {
            var field = new TargetField(4);
            field.Add(new float2(10f, 0f), 0.5f);
            // 반지름 0.25 탄: 중심 거리 0.75에서 닿음 → x = 9.25
            Assert.IsTrue(field.Sweep(float2.zero, new float2(20f, 0f), 0.25f, out float t, out int index));
            Assert.AreEqual(0, index);
            Assert.AreEqual(9.25f, t * 20f, Eps);
        }

        [Test]
        public void Sweep_Misses_WhenPassingBeside_OrPointingAway()
        {
            var field = new TargetField(4);
            field.Add(new float2(10f, 2f), 0.5f);
            Assert.IsFalse(field.Sweep(float2.zero, new float2(20f, 0f), 0.25f, out _, out _), "옆으로 지나감");
            Assert.IsFalse(field.Sweep(float2.zero, new float2(-20f, 2f), 0.25f, out _, out _), "반대 방향");
            Assert.IsFalse(field.Sweep(float2.zero, new float2(5f, 0f), 0.25f, out _, out _), "선분이 닿기 전에 끝남");
        }

        [Test]
        public void Sweep_PicksNearest_AndStartInsideIsZero()
        {
            var field = new TargetField(4);
            field.Add(new float2(15f, 0f), 0.5f);
            field.Add(new float2(8f, 0f), 0.5f);
            Assert.IsTrue(field.Sweep(float2.zero, new float2(20f, 0f), 0f, out _, out int nearest));
            Assert.AreEqual(1, nearest);

            Assert.IsTrue(field.Sweep(new float2(15.2f, 0f), new float2(20f, 0f), 0f, out float t, out int inside));
            Assert.AreEqual(0, inside);
            Assert.AreEqual(0f, t);
        }

        [Test]
        public void Add_FailsWhenFull_ClearResets()
        {
            var field = new TargetField(1);
            Assert.IsTrue(field.Add(float2.zero, 1f));
            Assert.IsFalse(field.Add(float2.zero, 1f));
            field.Clear();
            Assert.AreEqual(0, field.Count);
        }
    }

    public class BoltHitTests
    {
        private const float Eps = 1e-3f;
        private static readonly BoltParams Bolt = new BoltParams(speed: 20f, maxBounces: 1, lifetimeTicks: 600, radius: 0f);

        // x = 10에 세로 벽
        private static ObstacleField WallAtX10() =>
            new ObstacleField(new[] { new Aabb2(new float2(10f, -50f), new float2(11f, 50f)) });

        private static BoltStepEvents RunUntilDead(ref BoltState bolt, ObstacleField field, TargetField targets, out int hit)
        {
            BoltStepEvents all = BoltStepEvents.None;
            hit = -1;
            for (int i = 0; i < 300 && bolt.Alive; i++) all |= BoltSimulation.Step(ref bolt, Bolt, field, targets, out hit);
            return all;
        }

        [Test]
        public void TargetBeforeWall_HitsTarget_NoBounce()
        {
            var targets = new TargetField(4);
            targets.Add(new float2(6f, 0f), 0.5f);
            var bolt = BoltState.Spawn(float2.zero, new float2(1f, 0f), Bolt);

            BoltStepEvents events = RunUntilDead(ref bolt, WallAtX10(), targets, out int hit);

            Assert.AreEqual(0, hit);
            Assert.IsTrue((events & BoltStepEvents.HitTarget) != 0);
            Assert.IsTrue((events & BoltStepEvents.Bounced) == 0, "몬스터에는 튕기지 않는다");
            Assert.AreEqual(5.5f, bolt.Position.x, Eps, "표적 표면에서 멈춤");
        }

        [Test]
        public void WallBeforeTarget_BouncesThenHits()
        {
            // 벽 뒤가 아니라 튕겨 돌아오는 길목에 있는 표적: 벽 맞혀 돌려 쏘기
            var targets = new TargetField(4);
            targets.Add(new float2(5f, 5f), 0.5f);
            float2 dir = math.normalize(new float2(1f, 1f));
            var bolt = BoltState.Spawn(new float2(0f, -10f), dir, Bolt);   // (10, 0)에서 튕겨 (5, 5) 쪽으로

            BoltStepEvents events = RunUntilDead(ref bolt, WallAtX10(), targets, out int hit);

            Assert.IsTrue((events & BoltStepEvents.Bounced) != 0);
            Assert.IsTrue((events & BoltStepEvents.HitTarget) != 0);
            Assert.AreEqual(0, hit);
        }

        [Test]
        public void TargetBehindWall_NotHit()
        {
            var targets = new TargetField(4);
            targets.Add(new float2(14f, 0f), 0.5f); // 벽 너머
            var noBounce = new BoltParams(20f, 0, 600, 0f);
            var bolt = BoltState.Spawn(float2.zero, new float2(1f, 0f), noBounce);
            int hit = -1;
            for (int i = 0; i < 60 && bolt.Alive; i++) BoltSimulation.Step(ref bolt, noBounce, WallAtX10(), targets, out hit);
            Assert.AreEqual(-1, hit);
            Assert.IsFalse(bolt.Alive);
        }

        [Test]
        public void NullTargets_SameAsOldStep()
        {
            var a = BoltState.Spawn(float2.zero, math.normalize(new float2(1f, 0.4f)), Bolt);
            var b = a;
            for (int i = 0; i < 60; i++)
            {
                BoltSimulation.Step(ref a, Bolt, WallAtX10());
                BoltSimulation.Step(ref b, Bolt, WallAtX10(), new TargetField(1), out _);
                Assert.AreEqual(a.Position, b.Position);
            }
        }

        [Test]
        public void CatchUp_HitsTargetPassedDuringAdvance()
        {
            // 15틱(0.25초) 앞당기는 동안 3m 앞 몬스터를 지나친다 → 앞당기는 중 명중
            var targets = new TargetField(4);
            targets.Add(new float2(3f, 0f), 0.5f);
            var bolt = BoltState.Spawn(float2.zero, new float2(1f, 0f), Bolt);

            bool alive = FireRules.Advance(ref bolt, Bolt, ObstacleField.Empty, targets, 15, out int hit);

            Assert.IsFalse(alive);
            Assert.AreEqual(0, hit);
            Assert.AreEqual(2.5f, bolt.Position.x, Eps);
        }
    }
}
