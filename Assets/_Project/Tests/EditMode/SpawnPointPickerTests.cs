using System.Collections.Generic;
using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class SpawnPointPickerTests
    {
        private static readonly List<float3> TwoPoints = new List<float3> { new float3(-3, 0, 0), new float3(3, 0, 0) };

        [Test]
        public void NoOccupants_PicksFirst()
        {
            Assert.AreEqual(0, SpawnPointPicker.PickIndex(TwoPoints, new List<float3>(), 1f));
        }

        [Test]
        public void FirstOccupied_PicksSecond()
        {
            var occupants = new List<float3> { new float3(-3.2f, 0, 0) };
            Assert.AreEqual(1, SpawnPointPicker.PickIndex(TwoPoints, occupants, 1f));
        }

        [Test]
        public void OccupantMovedAway_PointIsFreeAgain()
        {
            var occupants = new List<float3> { new float3(10, 0, 0) };
            Assert.AreEqual(0, SpawnPointPicker.PickIndex(TwoPoints, occupants, 1f));
        }

        [Test]
        public void AllOccupied_FallsBackRoundRobin()
        {
            var occupants = new List<float3> { new float3(-3, 0, 0), new float3(3, 0, 0), new float3(3, 0, 0.1f) };
            Assert.AreEqual(1, SpawnPointPicker.PickIndex(TwoPoints, occupants, 1f));
        }

        [Test]
        public void NoPoints_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, SpawnPointPicker.PickIndex(new List<float3>(), new List<float3>(), 1f));
        }
    }
}
