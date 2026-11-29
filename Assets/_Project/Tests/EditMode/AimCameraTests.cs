using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class AimCameraTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void LookAhead_OnlyWhileAiming_AlongAim()
        {
            float2 offset = AimCamera.TargetLookAhead(true, new float2(0f, 2f), 4f);
            Assert.AreEqual(0f, offset.x, Eps);
            Assert.AreEqual(4f, offset.y, Eps, "방향 길이와 상관없이 정해진 거리");

            Assert.AreEqual(float2.zero, AimCamera.TargetLookAhead(false, new float2(0f, 1f), 4f));
            Assert.AreEqual(float2.zero, AimCamera.TargetLookAhead(true, float2.zero, 4f), "커서가 캐릭터 위");
        }

        [Test]
        public void Zoom_InWhileAiming()
        {
            Assert.AreEqual(0.85f, AimCamera.TargetZoom(true, 0.85f), Eps);
            Assert.AreEqual(1f, AimCamera.TargetZoom(false, 0.85f), Eps);
        }

        [Test]
        public void Damp_FrameRateIndependent()
        {
            // 0.1초를 한 번에 vs 1/60초씩 6번: 같은 결과
            float once = AimCamera.Damp(0f, 10f, 8f, 0.1f);
            float steps = 0f;
            for (int i = 0; i < 6; i++) steps = AimCamera.Damp(steps, 10f, 8f, 0.1f / 6f);
            Assert.AreEqual(once, steps, 1e-3f);
        }

        [Test]
        public void Damp_ApproachesWithoutOvershoot()
        {
            float v = AimCamera.Damp(0f, 10f, 8f, 10f);
            Assert.AreEqual(10f, v, 1e-3f);
            Assert.LessOrEqual(AimCamera.Damp(0f, 10f, 8f, 0.05f), 10f);
            Assert.AreEqual(0f, AimCamera.Damp(0f, 10f, 8f, 0f), Eps, "dt 0이면 그대로");
        }
    }
}
