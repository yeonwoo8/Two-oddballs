using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class QuarterViewMovementTests
    {
        private const float Eps = 1e-4f;

        private static void AssertVec(float3 expected, float3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Eps, "x");
            Assert.AreEqual(expected.y, actual.y, Eps, "y");
            Assert.AreEqual(expected.z, actual.z, Eps, "z");
        }

        [Test]
        public void NoInput_ReturnsZero()
        {
            AssertVec(float3.zero, QuarterViewMovement.ToWorldDirection(float2.zero, 45f));
        }

        [Test]
        public void YawZero_UpIsWorldForward_RightIsWorldRight()
        {
            AssertVec(new float3(0, 0, 1), QuarterViewMovement.ToWorldDirection(new float2(0, 1), 0f));
            AssertVec(new float3(1, 0, 0), QuarterViewMovement.ToWorldDirection(new float2(1, 0), 0f));
        }

        [Test]
        public void QuarterView45_UpGoesDiagonal()
        {
            // 쿼터뷰 카메라(yaw 45°)에서 W를 누르면 화면 위쪽 = 월드 (+X,+Z) 대각선
            float h = math.sqrt(0.5f);
            AssertVec(new float3(h, 0, h), QuarterViewMovement.ToWorldDirection(new float2(0, 1), 45f));
            AssertVec(new float3(h, 0, -h), QuarterViewMovement.ToWorldDirection(new float2(1, 0), 45f));
        }

        [Test]
        public void DiagonalInput_IsClampedToUnitLength()
        {
            float3 dir = QuarterViewMovement.ToWorldDirection(new float2(1, 1), 45f);
            Assert.AreEqual(1f, math.length(dir), Eps, "대각선 입력이 더 빠르면 안 됨");
        }

        [Test]
        public void PartialStick_KeepsAnalogMagnitude()
        {
            float3 dir = QuarterViewMovement.ToWorldDirection(new float2(0, 0.5f), 0f);
            Assert.AreEqual(0.5f, math.length(dir), Eps);
        }

        [Test]
        public void HorizontalVelocity_ScalesBySpeed_AndHasNoVertical()
        {
            float3 v = QuarterViewMovement.HorizontalVelocity(new float2(0, 1), 0f, 6f);
            AssertVec(new float3(0, 0, 6), v);
        }

        [TestCase(0f, 90f, 30f, 30f)]
        [TestCase(0f, 10f, 30f, 10f)]       // 목표가 가까우면 정확히 도착
        [TestCase(170f, -170f, 30f, -170f)] // 180° 경계를 짧은 쪽으로 넘어감
        [TestCase(-170f, 170f, 5f, -175f)]
        public void RotateYawTowards_TakesShortestPath(float current, float target, float maxDelta, float expected)
        {
            Assert.AreEqual(expected, QuarterViewMovement.RotateYawTowards(current, target, maxDelta), Eps);
        }

        [Test]
        public void YawOf_MatchesDirection()
        {
            Assert.AreEqual(0f, QuarterViewMovement.YawOf(new float3(0, 0, 1)), Eps);
            Assert.AreEqual(90f, QuarterViewMovement.YawOf(new float3(1, 0, 0)), Eps);
            Assert.AreEqual(45f, QuarterViewMovement.YawOf(new float3(1, 0, 1)), Eps);
        }
    }
}
