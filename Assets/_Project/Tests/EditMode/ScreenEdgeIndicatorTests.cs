using Game.UI;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class ScreenEdgeIndicatorTests
    {
        private static readonly float2 Screen = new float2(1920, 1080);
        private const float Margin = 50f;
        private const float Eps = 1e-2f;

        [Test]
        public void OnScreen_NoIndicator()
        {
            Assert.IsFalse(ScreenEdgeIndicator.TryPlace(new float2(900, 500), false, Screen, Margin, out _, out _));
        }

        [Test]
        public void OffRight_ClampsToRightEdge_PointingRight()
        {
            Assert.IsTrue(ScreenEdgeIndicator.TryPlace(new float2(5000, 540), false, Screen, Margin, out float2 p, out float angle));
            Assert.AreEqual(1920 - Margin, p.x, Eps);
            Assert.AreEqual(540f, p.y, Eps);
            Assert.AreEqual(0f, angle, Eps);
        }

        [Test]
        public void OffCorner_StaysInsideMargins()
        {
            Assert.IsTrue(ScreenEdgeIndicator.TryPlace(new float2(-3000, -3000), false, Screen, Margin, out float2 p, out _));
            Assert.GreaterOrEqual(p.x, Margin - Eps);
            Assert.GreaterOrEqual(p.y, Margin - Eps);
            Assert.IsTrue(math.abs(p.x - Margin) < Eps || math.abs(p.y - Margin) < Eps, "가까운 변에 붙음");
        }

        [Test]
        public void BehindCamera_FlipsDirection()
        {
            // 카메라 뒤 대상은 화면 좌표가 뒤집혀 나온다: 오른쪽으로 찍혀도 왼쪽을 가리켜야 함
            Assert.IsTrue(ScreenEdgeIndicator.TryPlace(new float2(1500, 540), true, Screen, Margin, out float2 p, out _));
            Assert.AreEqual(Margin, p.x, Eps);
        }
    }
}
