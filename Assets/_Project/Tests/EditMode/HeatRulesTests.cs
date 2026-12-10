using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class HeatRulesTests
    {
        private const float Eps = 1e-3f;
        // 발당 10, 최대 100, 60에서 풀림, 0.5초 뒤부터 초당 50 냉각
        private static readonly HeatParams P = new HeatParams(perShot: 10f, max: 100f, unlockAt: 60f, coolDelay: 0.5f, coolPerSecond: 50f);
        private const double Interval = 0.12; // 연사 간격

        private static HeatState FireMany(int count, double start, out double lastTime)
        {
            var s = new HeatState();
            lastTime = start;
            for (int i = 0; i < count; i++)
            {
                lastTime = start + i * Interval;
                HeatRules.OnFire(ref s, lastTime, P);
            }
            return s;
        }

        [Test]
        public void EachShot_AddsPerShot()
        {
            var s = FireMany(3, 10.0, out double t);
            Assert.AreEqual(30f, HeatRules.HeatAt(s, t, P), Eps);
        }

        [Test]
        public void NoCoolingWithinDelay_ThenCoolsAtRate()
        {
            var s = FireMany(3, 10.0, out double t);                 // 30
            Assert.AreEqual(30f, HeatRules.HeatAt(s, t + 0.5, P), Eps, "0.5초까지는 그대로");
            Assert.AreEqual(20f, HeatRules.HeatAt(s, t + 0.7, P), Eps, "그 뒤 0.2초 × 50 = 10 식음");
            Assert.AreEqual(0f, HeatRules.HeatAt(s, t + 5.0, P), Eps, "0 아래로는 안 감");
        }

        [Test]
        public void TenthShot_Locks_NinthDoesNot()
        {
            var s = FireMany(9, 10.0, out double t9);
            Assert.IsFalse(HeatRules.IsLocked(s, t9));
            Assert.AreEqual(90f, HeatRules.HeatAt(s, t9, P), Eps);

            double t10 = t9 + Interval;
            HeatRules.OnFire(ref s, t10, P);
            Assert.IsTrue(HeatRules.IsLocked(s, t10));
            Assert.IsFalse(HeatRules.CanFire(s, t10 + 1.0));
        }

        [Test]
        public void Unlocks_WhenCooledTo60_After1Point3s()
        {
            var s = FireMany(10, 10.0, out double t10);
            // 0.5초 기다림 + (100 − 60) ÷ 50 = 1.3초
            Assert.IsFalse(HeatRules.CanFire(s, t10 + 1.29));
            Assert.IsTrue(HeatRules.CanFire(s, t10 + 1.3 + 1e-6));
            Assert.AreEqual(60f, HeatRules.HeatAt(s, t10 + 1.3 + 1e-6, P), 0.01f, "풀리는 순간 열 60");
        }

        [Test]
        public void AfterUnlock_FourShotsLockAgain()
        {
            var s = FireMany(10, 10.0, out double t10);
            double t = t10 + 1.3 + 1e-6;
            for (int i = 0; i < 3; i++) { HeatRules.OnFire(ref s, t, P); t += Interval; }
            Assert.IsFalse(HeatRules.IsLocked(s, t), "3발: 아직");
            HeatRules.OnFire(ref s, t, P);
            Assert.IsTrue(HeatRules.IsLocked(s, t), "60에서 이어지므로 4발째에 다시 잠김");
        }

        [Test]
        public void TimeBased_EqualsFrameStepping()
        {
            // 시각으로 계산한 값 = 프레임마다 조금씩 깎은 값 (프레임 속도와 무관)
            var s = FireMany(6, 10.0, out double t);                 // 60
            float stepped = HeatRules.HeatAt(s, t, P);
            double elapsed = 0;
            const double dt = 1.0 / 144.0;
            for (int i = 0; i < 288; i++)                             // 2초
            {
                elapsed += dt;
                if (elapsed > P.CoolDelay) stepped = System.Math.Max(0f, stepped - (float)(dt * P.CoolPerSecond));
            }
            Assert.AreEqual(HeatRules.HeatAt(s, t + elapsed, P), stepped, 0.5f);
        }

        [Test]
        public void Reset_ClearsHeatAndLock()
        {
            var s = FireMany(10, 10.0, out double t);
            HeatRules.Reset(ref s);
            Assert.AreEqual(0f, HeatRules.HeatAt(s, t, P), Eps);
            Assert.IsTrue(HeatRules.CanFire(s, t));
        }
    }
}
