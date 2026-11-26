using Game.Ship;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class WallOcclusionTests
    {
        private const float MinDot = 0.5f;
        // 기본 쿼터뷰 카메라: yaw 45° → +X+Z 쪽을 본다. 카메라는 -X-Z 쪽에 있다
        private static readonly float2 QuarterView = math.normalize(new float2(1f, 1f));

        [Test]
        public void WallBetweenCameraAndCenter_IsHidden()
        {
            Assert.IsTrue(WallOcclusion.ShouldHide(new float2(-5.3f, -5.3f), QuarterView, MinDot));
        }

        [Test]
        public void FarWall_IsVisible()
        {
            Assert.IsFalse(WallOcclusion.ShouldHide(new float2(5.3f, 5.3f), QuarterView, MinDot));
        }

        [Test]
        public void SideWall_IsVisible()
        {
            // 카메라 쪽에서 90° 벗어난 벽
            Assert.IsFalse(WallOcclusion.ShouldHide(new float2(-5.3f, 5.3f), QuarterView, MinDot));
        }

        [Test]
        public void ResultDoesNotDependOnVectorLength()
        {
            float2 piece = new float2(-1f, -2f);
            Assert.AreEqual(
                WallOcclusion.ShouldHide(piece, QuarterView, MinDot),
                WallOcclusion.ShouldHide(piece * 7f, QuarterView * 0.1f, MinDot));
        }

        [Test]
        public void ZeroVectors_AreNotHidden()
        {
            Assert.IsFalse(WallOcclusion.ShouldHide(float2.zero, QuarterView, MinDot));
            Assert.IsFalse(WallOcclusion.ShouldHide(new float2(-5f, -5f), float2.zero, MinDot));
        }

        [TestCase(30f, true)]
        [TestCase(55f, true)]
        [TestCase(65f, false)]
        [TestCase(120f, false)]
        public void HidesOnlyWithin60Degrees_OfCameraSide(float degreesFromCameraSide, bool hidden)
        {
            float2 toCamera = -QuarterView;
            math.sincos(math.radians(degreesFromCameraSide), out float s, out float c);
            float2 piece = new float2(toCamera.x * c - toCamera.y * s, toCamera.x * s + toCamera.y * c) * 7.5f;
            Assert.AreEqual(hidden, WallOcclusion.ShouldHide(piece, QuarterView, MinDot));
        }
    }
}
