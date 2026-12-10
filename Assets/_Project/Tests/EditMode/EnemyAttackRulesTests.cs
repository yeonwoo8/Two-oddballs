using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public sealed class EnemyAttackRulesTests
    {
        private static readonly EnemyAttackParams P = new EnemyAttackParams(1.6f, 0.5f, 1.5f, 10);

        [Test]
        public void NoTarget_StaysReady()
        {
            var s = new EnemyAttackState();
            Assert.AreEqual(AttackEvent.None, EnemyAttackRules.Tick(ref s, 10.0, false, P));
            Assert.AreEqual(AttackPhase.Ready, s.Phase);
        }

        [Test]
        public void TargetInRange_WindupThenStrikeAfterHalfSecond()
        {
            var s = new EnemyAttackState();
            Assert.AreEqual(AttackEvent.WindupStarted, EnemyAttackRules.Tick(ref s, 10.0, true, P));
            Assert.AreEqual(AttackEvent.None, EnemyAttackRules.Tick(ref s, 10.49, true, P));
            Assert.AreEqual(AttackEvent.Strike, EnemyAttackRules.Tick(ref s, 10.5, true, P));
            Assert.AreEqual(AttackPhase.Recover, s.Phase);
        }

        [Test]
        public void LeavingRangeDuringWindup_StillStrikes_CallerChecksRange()
        {
            // 예고는 끝까지 간다(몬스터가 헛친다). 맞는지는 치는 순간의 거리로 호출자가 정한다
            var s = new EnemyAttackState();
            EnemyAttackRules.Tick(ref s, 0.0, true, P);
            Assert.AreEqual(AttackEvent.Strike, EnemyAttackRules.Tick(ref s, 0.6, false, P));
            Assert.IsFalse(EnemyAttackRules.InRange(float2.zero, new float2(2f, 0f), P.Range), "빠져나감 → 안 맞음");
            Assert.IsTrue(EnemyAttackRules.InRange(float2.zero, new float2(1.5f, 0f), P.Range), "붙어 있음 → 맞음");
        }

        [Test]
        public void StayingClose_NextAttackStartsWithWindupAgain()
        {
            var s = new EnemyAttackState();
            EnemyAttackRules.Tick(ref s, 0.0, true, P);
            EnemyAttackRules.Tick(ref s, 0.5, true, P); // 침
            Assert.AreEqual(AttackEvent.None, EnemyAttackRules.Tick(ref s, 1.9, true, P), "쉬는 중");
            Assert.AreEqual(AttackEvent.WindupStarted, EnemyAttackRules.Tick(ref s, 2.0, true, P), "쉬기 끝 → 바로 치지 않고 예고부터");
            Assert.AreEqual(AttackEvent.Strike, EnemyAttackRules.Tick(ref s, 2.5, true, P));
        }

        [Test]
        public void LongFrameHitch_StrikesOnlyOnce()
        {
            var s = new EnemyAttackState();
            EnemyAttackRules.Tick(ref s, 0.0, true, P);
            Assert.AreEqual(AttackEvent.Strike, EnemyAttackRules.Tick(ref s, 5.0, true, P), "5초 끊겨도");
            Assert.AreEqual(AttackPhase.Recover, s.Phase);
            // 쉬기는 실제로 친 시각(0.5) 기준 → 2.0에 끝났으므로 다음 갱신에서 바로 예고 (한 번에 두 번 치지 않음)
            Assert.AreEqual(AttackEvent.WindupStarted, EnemyAttackRules.Tick(ref s, 5.0, true, P));
        }

        [Test]
        public void SameTimeline_RegardlessOfFrameRate()
        {
            // 144fps와 20fps로 3초를 돌려도 치는 횟수가 같다
            Assert.AreEqual(CountStrikes(1.0 / 144.0), CountStrikes(1.0 / 20.0));
            Assert.AreEqual(2, CountStrikes(1.0 / 144.0), "0.5에 한 번, 2.5에 한 번");
        }

        private static int CountStrikes(double dt)
        {
            var s = new EnemyAttackState();
            int strikes = 0;
            for (double t = 0.0; t < 3.0; t += dt)
                if (EnemyAttackRules.Tick(ref s, t, true, P) == AttackEvent.Strike) strikes++;
            return strikes;
        }
    }
}
