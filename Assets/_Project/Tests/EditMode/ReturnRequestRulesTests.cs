using Game.Player;
using Game.Ship;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class ReturnRequestRulesTests
    {
        private static readonly float3 Point = new float3(0f, 0f, -14f);

        [Test]
        public void NearReturnPoint_OnPlanet_Ok() =>
            Assert.AreEqual(ReturnRequestResult.Ok,
                ReturnRequestRules.Validate(PlayerPlace.OnPlanet, false, true, new float3(1f, 0f, -13f), Point, 2.5f));

        [Test]
        public void AlreadyInShip_Rejected() =>
            Assert.AreEqual(ReturnRequestResult.NotOnPlanet,
                ReturnRequestRules.Validate(PlayerPlace.InShip, false, true, Point, Point, 2.5f));

        [Test]
        public void Dead_Rejected() =>
            Assert.AreEqual(ReturnRequestResult.Dead,
                ReturnRequestRules.Validate(PlayerPlace.OnPlanet, true, true, Point, Point, 2.5f));

        [Test]
        public void NoReturnPointOnPlanet_Rejected() =>
            Assert.AreEqual(ReturnRequestResult.NoReturnPoint,
                ReturnRequestRules.Validate(PlayerPlace.OnPlanet, false, false, Point, Point, 2.5f));

        [Test]
        public void TooFar_Rejected() =>
            Assert.AreEqual(ReturnRequestResult.TooFar,
                ReturnRequestRules.Validate(PlayerPlace.OnPlanet, false, true, new float3(0f, 0f, -11f), Point, 2.5f));

        [Test]
        public void HeightDifference_Ignored() =>
            Assert.AreEqual(ReturnRequestResult.Ok,
                ReturnRequestRules.Validate(PlayerPlace.OnPlanet, false, true, new float3(0f, 5f, -14f), Point, 2.5f));

        [Test]
        public void ExactlyOnEdge_Ok() =>
            Assert.AreEqual(ReturnRequestResult.Ok,
                ReturnRequestRules.Validate(PlayerPlace.OnPlanet, false, true, new float3(2.5f, 0f, -14f), Point, 2.5f));
    }
}
