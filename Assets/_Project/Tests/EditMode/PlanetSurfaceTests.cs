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

        private static float3 Toward(float3 from, float3 to) => math.normalize(to - from);

        [Test]
        public void CursorRay_HitsGroundPointItAimsAt()
        {
            var s = new PlanetSurface(60f, Walk);
            var camera = new float3(0f, 14f, -10f);
            var ground = new float2(6f, -4f);
            Assert.IsTrue(s.TryPoint(camera, Toward(camera, new float3(ground.x, s.HeightAt(ground), ground.y)), out float2 xz));
            Assert.Less(math.distance(ground, xz), 0.01f);
        }

        [Test]
        public void CursorRay_PastHorizon_DoesNotJump()
        {
            // 커서를 땅에서 하늘로 조금씩 올려도 가리키는 곳이 갑자기 튀지 않는다
            var s = new PlanetSurface(60f, Walk);
            var camera = new float3(0f, 14f, -10f);
            float2 previous = default;
            float largest = 0f;
            for (int i = 0; i <= 6000; i++)
            {
                float pitch = math.radians(-60f + i * 0.01f); // 아래 60° → 수평
                Assert.IsTrue(s.TryPoint(camera, new float3(0f, math.sin(pitch), math.cos(pitch)), out float2 xz));
                if (i > 0) largest = math.max(largest, math.distance(previous, xz));
                previous = xz;
            }
            Assert.Less(largest, 1.5f);
        }

        [Test]
        public void CursorRay_GroundBehindCamera_IsFalse()
        {
            // 우주선(y -300)에서 막 순간이동해 카메라가 아직 행성 아래에 있는 프레임
            var s = new PlanetSurface(60f, Walk);
            Assert.IsFalse(s.TryPoint(new float3(0f, -288f, -10f), Toward(new float3(0f, 14f, -10f), float3.zero), out _));
        }

        [Test]
        public void CursorRay_Flat_UsesPlane()
        {
            var s = new PlanetSurface(0f, Walk);
            Assert.IsTrue(s.TryPoint(new float3(0f, 10f, 0f), math.normalize(new float3(1f, -1f, 0f)), out float2 xz));
            Assert.Less(math.distance(new float2(10f, 0f), xz), 1e-3f);
            Assert.IsFalse(s.TryPoint(new float3(0f, 10f, 0f), new float3(0f, 1f, 0f), out _));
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
