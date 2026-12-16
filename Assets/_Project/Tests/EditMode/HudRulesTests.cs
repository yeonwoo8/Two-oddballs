using Game.UI;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    /// <summary>HUD 규칙: 행성 보석 게이지, 가방 홀로그램.</summary>
    public sealed class HudRulesTests
    {
        [Test]
        public void GemGauge_ShowsCarriedAfterFilled_AndStopsAtFull()
        {
            Assert.AreEqual(0.68f, GemGaugeRules.Filled(68, 100), 1e-5f);
            Assert.AreEqual(0.92f, GemGaugeRules.WithCarried(68, 24, 100), 1e-5f);
            Assert.AreEqual(1f, GemGaugeRules.WithCarried(68, 50, 100), "넘치게 들고 있어도 막대 밖으로 안 나간다");
            Assert.AreEqual(0f, GemGaugeRules.Filled(5, 0));
        }

        [TestCase(68, 100, 68)]
        [TestCase(199, 200, 99)] // 다 차기 전에는 100이 아니다
        [TestCase(200, 200, 100)]
        [TestCase(250, 200, 100)]
        public void GemGauge_Percent(int gauge, int required, int expected)
        {
            Assert.AreEqual(expected, GemGaugeRules.Percent(gauge, required));
        }

        [Test]
        public void HoldGate_OpensOnlyWhileHeld()
        {
            var gate = new HoldGate();
            Assert.IsFalse(gate.Step(true, 0.1f, 0.15f));
            Assert.IsFalse(gate.Step(false, 0.1f, 0.15f), "톡 누르면 안 열린다");
            Assert.IsFalse(gate.Step(true, 0.1f, 0.15f), "기다린 시간은 다시 처음부터");
            Assert.IsTrue(gate.Step(true, 0.1f, 0.15f));
            Assert.IsFalse(gate.Step(false, 0.01f, 0.15f), "떼면 바로 닫힌다");
        }

        [Test]
        public void Hologram_FillSlots_OnlyHeldItems_FromTheFront()
        {
            var slots = new int[3];
            // 0 골드, 1 지금 행성 보석, 2 지난 행성 보석(없음), 3 캡슐, 4 나중 아이템
            Assert.AreEqual(2, HologramRules.FillSlots(new[] { 148, 24, 0, 2, 1 }, 0, 1, slots));
            Assert.AreEqual(new[] { 3, 4, -1 }, slots);
            Assert.AreEqual(3, HologramRules.FillSlots(new[] { 1, 1, 1, 1, 1 }, -1, -1, slots), "칸보다 많으면 칸만큼만");
            Assert.AreEqual(0, HologramRules.FillSlots(new[] { 5, 5 }, 0, 1, slots));
            Assert.AreEqual(new[] { -1, -1, -1 }, slots);
        }

        [Test]
        public void Hologram_PrefersLeft_FlipsAtEdge_StaysOnScreen()
        {
            Assert.AreEqual(-1, HologramRules.Side(0f, 110f, 440f, 960f, 24f));
            Assert.AreEqual(1, HologramRules.Side(-500f, 110f, 440f, 960f, 24f));

            var size = new float2(440f, 600f);
            float2 middle = HologramRules.Center(float2.zero, -1, 110f, size, 540f, 24f);
            Assert.AreEqual(-330f, middle.x, 1e-3f);
            Assert.AreEqual(0f, middle.y, 1e-3f);
            Assert.AreEqual(216f, HologramRules.Center(new float2(0f, 500f), -1, 110f, size, 540f, 24f).y, 1e-3f);
        }
    }
}
