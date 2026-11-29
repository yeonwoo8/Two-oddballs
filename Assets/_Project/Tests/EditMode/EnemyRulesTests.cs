using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class HealthTests
    {
        [Test]
        public void Damage_ReducesCurrent()
        {
            var h = new Health(30);
            DamageResult r = h.ApplyDamage(10);
            Assert.AreEqual(10, r.Applied);
            Assert.IsFalse(r.Died);
            Assert.AreEqual(20, h.Current);
        }

        [Test]
        public void Overkill_ClampsAtZero_AndDiesOnce()
        {
            var h = new Health(30);
            DamageResult r = h.ApplyDamage(50);
            Assert.AreEqual(30, r.Applied, "남은 체력만큼만 깎임");
            Assert.IsTrue(r.Died);
            Assert.AreEqual(0, h.Current);

            // 같은 프레임에 두 번째 탄이 맞아도 사망은 한 번
            DamageResult again = h.ApplyDamage(10);
            Assert.AreEqual(0, again.Applied);
            Assert.IsFalse(again.Died);
        }

        [Test]
        public void ZeroOrNegativeDamage_Ignored()
        {
            var h = new Health(30);
            Assert.AreEqual(0, h.ApplyDamage(0).Applied);
            Assert.AreEqual(0, h.ApplyDamage(-5).Applied);
            Assert.AreEqual(30, h.Current);
        }

        [Test]
        public void Reset_RestoresMax()
        {
            var h = new Health(30);
            h.ApplyDamage(30);
            h.Reset();
            Assert.AreEqual(30, h.Current);
            Assert.IsFalse(h.IsDead);
        }

        [Test]
        public void MaxBelowOne_BecomesOne()
        {
            Assert.AreEqual(1, new Health(0).Max);
        }
    }

    public class ChaseTargetPickerTests
    {
        [Test]
        public void PicksNearest_IgnoringHeight()
        {
            var candidates = new List<float3> { new float3(10, 0, 0), new float3(3, 50, 0), new float3(-6, 0, 0) };
            Assert.AreEqual(1, ChaseTargetPicker.PickNearest(float3.zero, candidates), "높이 차이는 거리에 넣지 않음");
        }

        [Test]
        public void NoCandidates_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, ChaseTargetPicker.PickNearest(float3.zero, new List<float3>()));
        }
    }

    public class EnemySpawnRulesTests
    {
        [Test]
        public void SpawnsOnlyWhenSomeoneOnPlanet_BelowMax_AndTimeReached()
        {
            Assert.IsTrue(EnemySpawnRules.ShouldSpawn(alive: 0, maxAlive: 3, anyPlayerOnPlanet: true, now: 5, nextSpawnTime: 5));
            Assert.IsFalse(EnemySpawnRules.ShouldSpawn(0, 3, anyPlayerOnPlanet: false, now: 5, nextSpawnTime: 0), "둘 다 우주선 안");
            Assert.IsFalse(EnemySpawnRules.ShouldSpawn(alive: 3, maxAlive: 3, true, 5, 0), "최대 수");
            Assert.IsFalse(EnemySpawnRules.ShouldSpawn(0, 3, true, now: 4.9, nextSpawnTime: 5), "간격 전");
        }
    }

    public class EnemySteeringTests
    {
        private const float Eps = 1e-4f;
        private static readonly SteeringParams P = new SteeringParams(speed: 3f, stopDistance: 1.2f, separationRadius: 1.5f, separationWeight: 2f);
        private static readonly List<float2> None = new List<float2>();

        [Test]
        public void MovesTowardWaypoint_AtSpeed()
        {
            float2 v = EnemySteering.Velocity(float2.zero, new float2(0, 10), distanceToTarget: 10f, None, P);
            Assert.AreEqual(0f, v.x, Eps);
            Assert.AreEqual(3f, v.y, Eps);
        }

        [Test]
        public void WithinStopDistance_Stops()
        {
            float2 v = EnemySteering.Velocity(float2.zero, new float2(0, 1), distanceToTarget: 1f, None, P);
            Assert.AreEqual(0f, math.length(v), Eps);
        }

        [Test]
        public void CloseNeighbor_PushesAway_SelfAndFarIgnored()
        {
            // 멈춘 상태에서 오른쪽 0.5m에 동료 → 왼쪽으로 밀려남. 자기 자신(거리 0)과 먼 동료는 무시
            var neighbors = new List<float2> { float2.zero, new float2(0.5f, 0f), new float2(-10f, 0f) };
            float2 v = EnemySteering.Velocity(float2.zero, float2.zero, distanceToTarget: 0f, neighbors, P);
            Assert.Less(v.x, 0f);
            Assert.AreEqual(0f, v.y, Eps);
        }

        [Test]
        public void SeekPlusSeparation_NeverExceedsSpeed()
        {
            var neighbors = new List<float2> { new float2(0f, -0.1f) }; // 바로 뒤에 붙음 → 앞으로 세게 밀림
            float2 v = EnemySteering.Velocity(float2.zero, new float2(0, 10), 10f, neighbors, P);
            Assert.LessOrEqual(math.length(v), P.Speed + Eps);
        }
    }
}
