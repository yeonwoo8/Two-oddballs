using Game.UI;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class HealthBarRulesTests
    {
        private static readonly float2 Screen = new float2(1920, 1080);

        [Test]
        public void Fill_IsRatio_Clamped()
        {
            Assert.AreEqual(0.5f, HealthBarRules.Fill(15, 30), 1e-5f);
            Assert.AreEqual(1f, HealthBarRules.Fill(40, 30), 1e-5f);
            Assert.AreEqual(0f, HealthBarRules.Fill(-5, 30), 1e-5f);
            Assert.AreEqual(0f, HealthBarRules.Fill(10, 0), 1e-5f);
        }

        [Test]
        public void Show_OnlyAlive_InFront_AndOnScreen()
        {
            Assert.IsTrue(HealthBarRules.ShouldShow(30, new float3(900, 500, 10), Screen, 40));
            Assert.IsFalse(HealthBarRules.ShouldShow(0, new float3(900, 500, 10), Screen, 40), "죽음");
            Assert.IsFalse(HealthBarRules.ShouldShow(30, new float3(900, 500, -1), Screen, 40), "카메라 뒤");
            Assert.IsFalse(HealthBarRules.ShouldShow(30, new float3(3000, 500, 10), Screen, 40), "화면 밖");
            Assert.IsTrue(HealthBarRules.ShouldShow(30, new float3(1950, 500, 10), Screen, 40), "여백 안이면 표시");
        }
    }
}
