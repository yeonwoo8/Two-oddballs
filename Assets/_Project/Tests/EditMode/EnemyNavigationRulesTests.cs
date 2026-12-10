using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public sealed class EnemyNavigationRulesTests
    {
        // 벽: 걸을 수 있는 쪽이 +x (벽은 x=0 왼쪽)
        private static readonly float2 WallNormal = new float2(1f, 0f);

        [Test]
        public void Slide_HeadOn_Stops()
        {
            float2 r = WallSlide.Project(new float2(-1f, 0f), WallNormal);
            Assert.AreEqual(0f, math.length(r), 1e-5f);
        }

        [Test]
        public void Slide_Diagonal_KeepsParallelPart()
        {
            float2 r = WallSlide.Project(new float2(-1f, 1f), WallNormal);
            Assert.AreEqual(0f, r.x, 1e-5f, "벽 쪽 성분은 지움");
            Assert.AreEqual(1f, r.y, 1e-5f, "벽과 나란한 성분은 그대로");
        }

        [Test]
        public void Slide_MovingAway_Unchanged()
        {
            float2 step = new float2(0.5f, 0.3f);
            float2 r = WallSlide.Project(step, WallNormal);
            Assert.AreEqual(step.x, r.x, 1e-6f);
            Assert.AreEqual(step.y, r.y, 1e-6f);
        }

        [Test]
        public void Stuck_MovingFine_NeverStuck()
        {
            var s = new StuckState();
            for (int i = 0; i <= 100; i++)
                Assert.IsFalse(StuckRules.Update(ref s, new float2(i * 0.05f, 0f), i * 0.02, true, 0.2f, 0.5f));
        }

        [Test]
        public void Stuck_NotMovingWhileWanting_StuckOnceThenResets()
        {
            var s = new StuckState();
            StuckRules.Update(ref s, float2.zero, 0.0, true, 0.2f, 0.5f);
            Assert.IsFalse(StuckRules.Update(ref s, new float2(0.05f, 0f), 0.4, true, 0.2f, 0.5f), "0.5초 안");
            Assert.IsTrue(StuckRules.Update(ref s, new float2(0.05f, 0f), 0.5, true, 0.2f, 0.5f), "0.5초 동안 0.2m도 못 감");
            Assert.IsFalse(StuckRules.Update(ref s, new float2(0.05f, 0f), 0.6, true, 0.2f, 0.5f), "한 번 알린 뒤 다시 잰다");
            Assert.IsTrue(StuckRules.Update(ref s, new float2(0.05f, 0f), 1.0, true, 0.2f, 0.5f), "계속 걸려 있으면 다음 창에서 또");
        }

        [Test]
        public void Stuck_StandingStillOnPurpose_NotStuck()
        {
            // 대상 옆에서 멈춤, 공격 예고 중
            var s = new StuckState();
            for (int i = 0; i <= 100; i++)
                Assert.IsFalse(StuckRules.Update(ref s, float2.zero, i * 0.1, false, 0.2f, 0.5f));
        }
    }
}
