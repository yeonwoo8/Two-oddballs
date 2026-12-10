using Game.Player;
using Game.Ship;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class ExitRequestRulesTests
    {
        private static readonly float3 Door = new float3(0, 1.2f, 7f);
        private const float Range = 3f;

        [Test]
        public void InShip_NearDoor_Ok()
        {
            Assert.AreEqual(ExitRequestResult.Ok,
                ExitRequestRules.Validate(PlayerPlace.InShip, new float3(0, 0, 5f), Door, Range));
        }

        [Test]
        public void InShip_FarFromDoor_TooFar()
        {
            Assert.AreEqual(ExitRequestResult.TooFar,
                ExitRequestRules.Validate(PlayerPlace.InShip, new float3(0, 0, 0), Door, Range));
        }

        [Test]
        public void OnPlanet_EvenAtDoor_NotInShip()
        {
            // 이미 나간 플레이어가 요청을 다시 보내도(더블 클릭, 지연된 패킷) 두 번 착륙하지 않는다
            Assert.AreEqual(ExitRequestResult.NotInShip,
                ExitRequestRules.Validate(PlayerPlace.OnPlanet, new float3(0, 0, 6.5f), Door, Range));
        }

        [Test]
        public void HeightDifference_IsIgnored()
        {
            // 문 중심은 1.2m 높이, 플레이어 발은 0m. 수평으로 2m면 범위 안이다
            Assert.AreEqual(ExitRequestResult.Ok,
                ExitRequestRules.Validate(PlayerPlace.InShip, new float3(0, 0, 5f), new float3(0, 2.5f, 7f), Range));
        }

        [Test]
        public void ExactlyAtRange_Ok()
        {
            Assert.AreEqual(ExitRequestResult.Ok,
                ExitRequestRules.Validate(PlayerPlace.InShip, new float3(0, 0, 7f - Range), Door, Range));
        }
    
        [Test]
        public void WaitingRespawn_Rejected_EvenAtDoor()
        {
            Assert.AreEqual(ExitRequestResult.RespawnWait,
                ExitRequestRules.Validate(PlayerPlace.InShip, new float3(0, 0, 7f), Door, Range, waitingRespawn: true));
        }
}
}
