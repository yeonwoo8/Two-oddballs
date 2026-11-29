using System.Collections.Generic;
using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class FusionOrbRulesTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void FormedAt_WaitsForFartherBolt()
        {
            // A는 교차점까지 11m, B는 22m, 탄속 22 → B가 1초 뒤 도착해야 합체
            double formed = FusionOrbRules.FormedAt(10.0, new float2(-11, 0), new float2(0, -22), float2.zero, 22f);
            Assert.AreEqual(11.0, formed, 1e-6);
        }

        [Test]
        public void Phase_FormingThenReadyThenLaunchesByItself()
        {
            // 합체 1.0초, 1.5초 떠 있다가 2.5초에 스스로 출발
            Assert.AreEqual(FusionOrbPhase.Forming, FusionOrbRules.PhaseAt(0.5, 1.0, 2.5));
            Assert.AreEqual(FusionOrbPhase.Ready, FusionOrbRules.PhaseAt(1.0, 1.0, 2.5));
            Assert.AreEqual(FusionOrbPhase.Ready, FusionOrbRules.PhaseAt(2.4, 1.0, 2.5));
            Assert.AreEqual(FusionOrbPhase.Launched, FusionOrbRules.PhaseAt(2.5, 1.0, 2.5));
        }

        [Test]
        public void PickNearest_WithinRadius()
        {
            var targets = new List<float2> { new float2(10, 0), new float2(3, 4), new float2(-40, 0) };
            Assert.AreEqual(1, FusionOrbRules.PickNearest(float2.zero, targets, 30f));
            Assert.AreEqual(-1, FusionOrbRules.PickNearest(float2.zero, new List<float2> { new float2(40, 0) }, 30f), "반경 밖");
            Assert.AreEqual(-1, FusionOrbRules.PickNearest(float2.zero, new List<float2>(), 30f));
        }

        [Test]
        public void Homing_TurnIsLimited()
        {
            // 목표가 바로 뒤(180°)여도 한 걸음에 turnRate·dt만큼만 돈다
            float2 pos = float2.zero, dir = new float2(1, 0);
            FusionOrbRules.HomingStep(ref pos, ref dir, true, new float2(-10, 0.001f), speed: 10f, turnRateDegrees: 90f, dt: 0.5f);
            float turned = math.degrees(math.atan2(dir.y, dir.x));
            Assert.AreEqual(45f, math.abs(turned), 0.1f);
            Assert.AreEqual(5f, math.length(pos), Eps, "속도 × dt");
        }

        [Test]
        public void Homing_ReachesTarget()
        {
            float2 pos = float2.zero, dir = new float2(0, 1); // 옆을 보고 출발
            float2 target = new float2(8, 0);
            bool reached = false;
            for (int i = 0; i < 300 && !reached; i++)
            {
                FusionOrbRules.HomingStep(ref pos, ref dir, true, target, 12f, 360f, 1f / 60f);
                reached = math.distance(pos, target) < 0.5f;
            }
            Assert.IsTrue(reached);
        }

        [Test]
        public void Homing_NoTarget_GoesStraight()
        {
            float2 pos = float2.zero, dir = new float2(0, 1);
            FusionOrbRules.HomingStep(ref pos, ref dir, false, float2.zero, 10f, 360f, 0.1f);
            Assert.AreEqual(0f, pos.x, Eps);
            Assert.AreEqual(1f, pos.y, Eps);
        }
    }
}
