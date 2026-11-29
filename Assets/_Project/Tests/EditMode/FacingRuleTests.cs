using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class FacingRuleTests
    {
        private static readonly float2 Forward = new float2(0, 1);
        private static readonly float2 Back = new float2(0, -1);
        private static readonly float2 Right = new float2(1, 0);

        private static void AssertDir(float2 expected, float2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-5f);
            Assert.AreEqual(expected.y, actual.y, 1e-5f);
        }

        [Test]
        public void OnPlanet_FacesAim_EvenWhenMovingAway()
        {
            // 앞으로 달리면서 뒤를 쏘면 몸은 뒤(조준)를 본다 → 탄이 등에서 나가지 않는다
            AssertDir(Back, FacingRule.TargetDirection(PlayerPlace.OnPlanet, Forward, true, Back));
        }

        [Test]
        public void OnPlanet_StandingStill_FacesAim()
        {
            AssertDir(Right, FacingRule.TargetDirection(PlayerPlace.OnPlanet, float2.zero, true, Right));
        }

        [Test]
        public void OnPlanet_NoAim_FacesMove()
        {
            // 커서가 캐릭터 바로 위 등으로 조준이 없으면 이동 방향
            AssertDir(Forward, FacingRule.TargetDirection(PlayerPlace.OnPlanet, Forward, false, float2.zero));
        }

        [Test]
        public void InShip_IgnoresAim_FacesMove()
        {
            AssertDir(Forward, FacingRule.TargetDirection(PlayerPlace.InShip, Forward, true, Back));
        }

        [Test]
        public void InShip_Standing_KeepsCurrent()
        {
            AssertDir(float2.zero, FacingRule.TargetDirection(PlayerPlace.InShip, float2.zero, true, Back));
        }

        [Test]
        public void AimTurnSpeed_OnlyOnPlanetWithAim()
        {
            Assert.IsTrue(FacingRule.UsesAimTurnSpeed(PlayerPlace.OnPlanet, true));
            Assert.IsFalse(FacingRule.UsesAimTurnSpeed(PlayerPlace.OnPlanet, false));
            Assert.IsFalse(FacingRule.UsesAimTurnSpeed(PlayerPlace.InShip, true));
        }
    }
}
