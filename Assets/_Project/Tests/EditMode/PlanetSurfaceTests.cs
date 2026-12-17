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
        public void Flat_WithoutRelief()
        {
            var s = new PlanetSurface(Walk);
            Assert.IsTrue(s.IsFlat);
            Assert.AreEqual(0f, s.HeightAt(new float2(25f, 3f)));
            Assert.AreEqual(new float3(0f, 1f, 0f), s.NormalAt(new float2(25f, 3f)));
            Assert.AreEqual(0f, s.SteepestSlopeDegrees(1f));
        }

        [Test]
        public void CursorRay_Flat_UsesPlane()
        {
            var s = new PlanetSurface(Walk);
            Assert.IsTrue(s.TryPoint(new float3(0f, 10f, 0f), math.normalize(new float3(1f, -1f, 0f)), out float2 xz));
            Assert.Less(math.distance(new float2(10f, 0f), xz), 1e-3f);
            Assert.IsFalse(s.TryPoint(new float3(0f, 10f, 0f), new float3(0f, 1f, 0f), out _));
        }

        [Test]
        public void CursorRay_Flat_GroundBehindCamera_IsFalse()
        {
            // 우주선(y -300)에서 막 순간이동해 카메라가 아직 행성 아래에 있는 프레임
            var s = new PlanetSurface(Walk);
            Assert.IsFalse(s.TryPoint(new float3(0f, -288f, -10f), math.normalize(new float3(0f, 302f, 10f)), out _));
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
