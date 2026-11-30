using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class ReactionRulesTests
    {
        private const int Pip = 0, Bloop = 1;
        private static readonly ReactionParams P = new ReactionParams(markSeconds: 2f, cooldownSeconds: 1.5f);

        [Test]
        public void FirstHit_LeavesMark()
        {
            var mark = ReactionMark.None;
            Assert.AreEqual(ReactionOutcome.Marked, ReactionRules.OnHit(ref mark, Pip, 10.0, P));
            Assert.AreEqual(Pip, mark.Color);
            Assert.IsTrue(ReactionRules.IsActive(mark, 11.9));
            Assert.IsFalse(ReactionRules.IsActive(mark, 12.0), "2초 뒤 사라짐");
        }

        [Test]
        public void OtherColorWithinTime_Reacts_AndConsumesMark()
        {
            var mark = ReactionMark.None;
            ReactionRules.OnHit(ref mark, Pip, 10.0, P);
            Assert.AreEqual(ReactionOutcome.Reacted, ReactionRules.OnHit(ref mark, Bloop, 11.0, P));
            Assert.IsFalse(ReactionRules.IsActive(mark, 11.0), "반응을 일으킨 탄은 표식을 남기지 않는다");
        }

        [Test]
        public void SameColor_OnlyRefreshes()
        {
            var mark = ReactionMark.None;
            ReactionRules.OnHit(ref mark, Pip, 10.0, P);
            Assert.AreEqual(ReactionOutcome.Marked, ReactionRules.OnHit(ref mark, Pip, 11.5, P));
            Assert.IsTrue(ReactionRules.IsActive(mark, 13.0), "시간 연장");
        }

        [Test]
        public void OtherColorAfterExpiry_JustMarks()
        {
            var mark = ReactionMark.None;
            ReactionRules.OnHit(ref mark, Pip, 10.0, P);
            Assert.AreEqual(ReactionOutcome.Marked, ReactionRules.OnHit(ref mark, Bloop, 12.5, P));
            Assert.AreEqual(Bloop, mark.Color);
        }

        [Test]
        public void Cooldown_BlocksSecondReaction_ThenAllows()
        {
            var mark = ReactionMark.None;
            ReactionRules.OnHit(ref mark, Pip, 10.0, P);
            ReactionRules.OnHit(ref mark, Bloop, 10.1, P);                       // 반응, 쿨타임 11.6까지
            ReactionRules.OnHit(ref mark, Pip, 10.2, P);                         // 표식
            Assert.AreEqual(ReactionOutcome.Marked, ReactionRules.OnHit(ref mark, Bloop, 10.3, P), "쿨타임 중");
            Assert.AreEqual(Bloop, mark.Color, "쿨타임 중 다른 색은 색을 바꿔 다음 기회를 만든다");
            Assert.AreEqual(ReactionOutcome.Reacted, ReactionRules.OnHit(ref mark, Pip, 11.7, P), "쿨타임 뒤");
        }
    }

    public class ResonanceGaugeTests
    {
        [Test]
        public void FillsByReactions_ClampsAtMax()
        {
            var g = new ResonanceGauge(100);
            for (int i = 0; i < 3; i++) g.Add(25);
            Assert.IsFalse(g.IsFull);
            Assert.AreEqual(25, g.Add(25));
            Assert.IsTrue(g.IsFull);
            Assert.AreEqual(0, g.Add(25), "가득 차면 더 안 오름");
            Assert.AreEqual(100, g.Current);
        }

        [Test]
        public void SpendAll_OnlyWhenFull()
        {
            var g = new ResonanceGauge(100);
            g.Add(75);
            Assert.IsFalse(g.TrySpendAll());
            Assert.AreEqual(75, g.Current);
            g.Add(25);
            Assert.IsTrue(g.TrySpendAll());
            Assert.AreEqual(0, g.Current);
        }

        [Test]
        public void NonPositiveAdd_Ignored()
        {
            var g = new ResonanceGauge(100);
            Assert.AreEqual(0, g.Add(0));
            Assert.AreEqual(0, g.Add(-10));
        }
    }
}
