using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class VeinMiningRulesTests
    {
        // 혼자 3초, 둘 1.5초, 가득 → 0 까지 10초, 다시 생김 60초
        private static readonly VeinParams P = new VeinParams(3f, 1.5f, 10f, 60f);

        private static VeinState Fresh(double now) => new VeinState { Since = now };

        [Test]
        public void Solo_TakesThreeSeconds()
        {
            var s = Fresh(0);
            VeinMiningRules.SetMiners(ref s, 0, 1, P);
            Assert.IsFalse(VeinMiningRules.IsMinedOut(s, 2.99, P));
            Assert.AreEqual(0.5f, VeinMiningRules.ProgressAt(s, 1.5, P), 1e-4f);
            Assert.IsTrue(VeinMiningRules.IsMinedOut(s, 3.0, P));
        }

        [Test]
        public void Duo_TakesOneAndHalfSeconds()
        {
            var s = Fresh(0);
            VeinMiningRules.SetMiners(ref s, 0, 2, P);
            Assert.IsFalse(VeinMiningRules.IsMinedOut(s, 1.49, P));
            Assert.IsTrue(VeinMiningRules.IsMinedOut(s, 1.5, P));
        }

        [Test]
        public void SoloThenPartnerJoins_FinishesFaster()
        {
            var s = Fresh(0);
            VeinMiningRules.SetMiners(ref s, 0, 1, P);   // 1초 동안 혼자 → 1/3
            VeinMiningRules.SetMiners(ref s, 1.0, 2, P); // 남은 2/3를 둘이 → 1초
            Assert.AreEqual(1f / 3f, s.Progress, 1e-4f);
            Assert.IsFalse(VeinMiningRules.IsMinedOut(s, 1.99, P));
            Assert.IsTrue(VeinMiningRules.IsMinedOut(s, 2.0, P));
        }

        [Test]
        public void LetGo_DecaysSlowly_ThenResumes()
        {
            var s = Fresh(0);
            VeinMiningRules.SetMiners(ref s, 0, 1, P);   // 1.5초 → 0.5
            VeinMiningRules.SetMiners(ref s, 1.5, 0, P); // 놓음
            Assert.AreEqual(0.4f, VeinMiningRules.ProgressAt(s, 2.5, P), 1e-4f, "1초에 0.1씩 줄어듦");
            Assert.AreEqual(0f, VeinMiningRules.ProgressAt(s, 100, P), 1e-6f, "0 아래로는 안 감");
            VeinMiningRules.SetMiners(ref s, 2.5, 1, P); // 0.4에서 다시 → 남은 0.6 = 1.8초
            Assert.IsFalse(VeinMiningRules.IsMinedOut(s, 4.29, P));
            Assert.IsTrue(VeinMiningRules.IsMinedOut(s, 4.3, P));
        }

        [Test]
        public void Complete_OnlyOnce_EvenIfTwoSourcesSameTick()
        {
            var s = Fresh(0);
            VeinMiningRules.SetMiners(ref s, 0, 1, P);
            Assert.IsTrue(VeinMiningRules.TryComplete(ref s, 3.0, P), "손채굴");
            Assert.IsFalse(VeinMiningRules.TryComplete(ref s, 3.0, P), "같은 틱 돌진");
            Assert.IsFalse(VeinMiningRules.IsMinedOut(s, 3.1, P));
            VeinMiningRules.SetMiners(ref s, 3.2, 2, P);
            Assert.AreEqual(0, s.Miners, "다 캔 광맥엔 채굴자가 붙지 않음");
        }

        [Test]
        public void Charge_CanCompleteUntouchedVein()
        {
            var s = Fresh(0);
            Assert.IsTrue(VeinMiningRules.TryComplete(ref s, 5.0, P));
            Assert.AreEqual(65.0, s.RespawnAt, 1e-9);
        }

        [Test]
        public void Respawn_AfterSixtySeconds_FreshVein()
        {
            var s = Fresh(0);
            VeinMiningRules.TryComplete(ref s, 10.0, P);
            Assert.IsFalse(VeinMiningRules.TryRespawn(ref s, 69.9));
            Assert.IsTrue(VeinMiningRules.TryRespawn(ref s, 70.0));
            Assert.IsFalse(s.Completed);
            Assert.AreEqual(0f, VeinMiningRules.ProgressAt(s, 75.0, P), 1e-6f, "아무도 안 캐면 0 그대로");
            Assert.IsFalse(VeinMiningRules.TryRespawn(ref s, 80.0), "새 광맥은 다시 생기지 않음");
        }

        [Test]
        public void SameTimeline_DifferentFrameRates_SameResult()
        {
            // 매 프레임 같은 채굴자 수를 다시 기록해도 결과가 같다 (프레임 시간 의존 없음)
            foreach (double dt in new[] { 1.0 / 144.0, 1.0 / 20.0 })
            {
                var s = Fresh(0);
                double t = 0;
                double minedAt = -1;
                while (t < 5.0)
                {
                    int miners = t < 1.0 ? 1 : (t < 1.7 ? 0 : 2);
                    VeinMiningRules.SetMiners(ref s, t, miners, P);
                    if (minedAt < 0 && VeinMiningRules.IsMinedOut(s, t, P)) minedAt = t;
                    t += dt;
                }
                // 1초 혼자(1/3) → 0.7초 감소(-0.07) → 둘이 0.7366/0.6667 = 1.105초 → 약 2.805초
                Assert.AreEqual(2.805, minedAt, dt + 0.002, "dt=" + dt);
            }
        }
    }
}
