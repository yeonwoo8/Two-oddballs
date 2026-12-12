using Game.Level;
using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class PlanetSurfaceTests
    {
        private const float Walk = 30f;

        [Test]
        public void Top_IsZero() =>
            Assert.AreEqual(0f, new PlanetSurface(60f, Walk).HeightAt(float2.zero), 1e-4f);

        [TestCase(80f, -5.84f, 22.0f)]
        [TestCase(60f, -8.04f, 30.0f)]
        [TestCase(45f, -11.46f, 41.8f)]
        public void Edge_DropAndSlope(float radius, float drop, float slope)
        {
            var s = new PlanetSurface(radius, Walk);
            Assert.AreEqual(drop, s.HeightAt(new float2(Walk, 0f)), 0.01f);
            Assert.AreEqual(slope, s.EdgeSlopeDegrees, 0.1f);
        }

        [Test]
        public void SameDistance_SameHeight_AnyDirection()
        {
            var s = new PlanetSurface(60f, Walk);
            Assert.AreEqual(s.HeightAt(new float2(5f, 0f)), s.HeightAt(new float2(-3f, 4f)), 1e-4f);
        }

        [Test]
        public void Normal_MatchesSlopeOfHeight()
        {
            var s = new PlanetSurface(60f, Walk);
            var p = new float2(12f, -9f);
            const float h = 0.05f;
            float dx = (s.HeightAt(p + new float2(h, 0f)) - s.HeightAt(p - new float2(h, 0f))) / (2f * h);
            float dz = (s.HeightAt(p + new float2(0f, h)) - s.HeightAt(p - new float2(0f, h))) / (2f * h);
            float3 expected = math.normalize(new float3(-dx, 1f, -dz));
            Assert.Less(math.distance(expected, s.NormalAt(p)), 1e-3f);
        }

        [Test]
        public void Flat_WhenRadiusZero()
        {
            var s = new PlanetSurface(0f, Walk);
            Assert.AreEqual(0f, s.HeightAt(new float2(25f, 3f)));
            Assert.AreEqual(new float3(0f, 1f, 0f), s.NormalAt(new float2(25f, 3f)));
            Assert.AreEqual(0f, s.EdgeSlopeDegrees);
        }

        [Test]
        public void BeyondEdge_StaysAtEdgeHeight()
        {
            var s = new PlanetSurface(45f, Walk);
            Assert.AreEqual(s.HeightAt(new float2(Walk, 0f)), s.HeightAt(new float2(200f, 0f)), 1e-4f);
        }

        [TestCase(30f)]
        [TestCase(42f)]
        public void GroundStick_KeepsFeetOnDownhill(float slope)
        {
            // 내리막에서 발이 떨어지지 않으려면 누르는 속도가 땅이 내려가는 속도보다 빨라야 한다
            const float speed = 6f;
            float down = QuarterViewMovement.GroundedVerticalVelocity(-2f, speed, 45f);
            Assert.Less(down, -speed * math.tan(math.radians(slope)));
        }

        [Test]
        public void GroundStick_StandingStill_IsBaseValue() =>
            Assert.AreEqual(-2f, QuarterViewMovement.GroundedVerticalVelocity(-2f, 0f, 45f), 1e-5f);
    }
}
