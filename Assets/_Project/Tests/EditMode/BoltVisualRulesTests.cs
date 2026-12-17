using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode
{
    public class BoltVisualRulesTests
    {
        [Test]
        public void Remaining_GoesFromOneToZero()
        {
            Assert.AreEqual(1f, BoltVisualRules.Remaining(0f, 0.13f));
            Assert.AreEqual(0.5f, BoltVisualRules.Remaining(0.065f, 0.13f), 1e-4f);
            Assert.AreEqual(0f, BoltVisualRules.Remaining(0.2f, 0.13f));
            Assert.AreEqual(0f, BoltVisualRules.Remaining(0f, 0f), "0초면 보정 없음");
        }

        [Test]
        public void Start_UsesShownMuzzle_UnlessTooFar()
        {
            var near = new float2(1f, 0f);
            Assert.AreEqual(near, BoltVisualRules.Start(float2.zero, near, 1.5f));
            Assert.AreEqual(float2.zero, BoltVisualRules.Start(float2.zero, new float2(5f, 0f), 1.5f));
        }

        [Test]
        public void TailSeconds_IsDistanceOverSpeed_ZeroWhenTooShort()
        {
            Assert.AreEqual(0.02f, BoltVisualRules.TailSeconds(float2.zero, new float2(0.4f, 0f), 20f, 1f), 1e-5f);
            Assert.AreEqual(0.25f, BoltVisualRules.TailSeconds(float2.zero, new float2(5f, 0f), 20f, 1f), 1e-5f);
            Assert.AreEqual(0f, BoltVisualRules.TailSeconds(float2.zero, new float2(0.04f, 0f), 20f, 2f), "너무 짧음");
        }

        [Test]
        public void Tail_SpeedsUpSmoothly_FromBoltSpeedToEndScale()
        {
            // 4.2m를 20 → 40m/s로: 평균 30m/s라 0.14초
            const float distance = 4.2f, step = 0.01f;
            float seconds = BoltVisualRules.TailSeconds(float2.zero, new float2(distance, 0f), 20f, 2f);
            Assert.AreEqual(0.14f, seconds, 1e-4f);

            float SpeedAt(float a, float b) =>
                (BoltVisualRules.TailProgress(b, 2f) - BoltVisualRules.TailProgress(a, 2f)) * distance / ((b - a) * seconds);
            Assert.AreEqual(20f, SpeedAt(0f, step), 0.3f, "시작은 탄속 그대로");
            Assert.AreEqual(40f, SpeedAt(1f - step, 1f), 0.3f, "끝은 2배");
            Assert.AreEqual(1f, BoltVisualRules.TailProgress(1f, 2f), 1e-5f, "끝난 자리에 정확히 닿음");
            Assert.AreEqual(0.5f, BoltVisualRules.TailProgress(0.5f, 1f), 1e-5f, "1배면 고른 속도");
        }

        [Test]
        public void Offset_ScaleOne_VisualKeepsBoltSpeed()
        {
            // 판정 탄이 4.3m 앞에서 20m/s로 날 때, 그림도 프레임마다 같은 20m/s로만 나아간다
            var dir = new float2(1f, 0f);
            const float dt = 1f / 60f;
            float previous = 0f;
            for (int i = 1; i <= 40; i++)
            {
                float judged = 4.3f + 20f * dt * i;
                float shown = judged + BoltVisualRules.Offset(new float2(-4.3f, 0f), dir, 20f, 1f, dt * i, 0.35f).x;
                Assert.AreEqual(20f, (shown - previous) / dt, 0.01f, $"frame {i}");
                previous = shown;
            }
        }

        [Test]
        public void Offset_FasterScale_CatchesUp_AndSideFadesOut()
        {
            var dir = new float2(1f, 0f);
            // 1.5배속: 초당 10m씩 따라잡아 4m는 0.4초, 넘어가지 않음
            Assert.AreEqual(-2f, BoltVisualRules.Offset(new float2(-4f, 0f), dir, 20f, 1.5f, 0.2f, 0.35f).x, 1e-4f);
            Assert.AreEqual(0f, BoltVisualRules.Offset(new float2(-4f, 0f), dir, 20f, 1.5f, 1f, 0.35f).x, 1e-4f);
            // 옆 어긋남만 사라지고 뒤처진 거리는 남는다
            float2 late = BoltVisualRules.Offset(new float2(-4f, 1f), dir, 20f, 1f, 0.35f, 0.35f);
            Assert.AreEqual(-4f, late.x, 1e-4f);
            Assert.AreEqual(0f, late.y, 1e-4f);
        }
    }

    public class BoltTailsTests
    {
        private static BoltView NewView() => new GameObject("bolt").AddComponent<BoltView>();

        [Test]
        public void Tail_FliesToEnd_ThenIsReturnedOnce()
        {
            BoltView view = NewView();
            try
            {
                var tails = new BoltTails(4);
                tails.Add(view, float2.zero, new float2(4f, 0f), new Game.Level.ShotPath(float2.zero, 0.5f, 0f, 3f), 0.1f);

                tails.Advance(0.05f);
                Assert.AreEqual(2f, view.transform.position.x, 1e-3f, "절반 지점");
                Assert.IsFalse(tails.TryTakeFinished(out _), "아직 나는 중");

                tails.Advance(0.06f);
                Assert.AreEqual(4f, view.transform.position.x, 1e-3f, "끝난 자리를 넘지 않음");
                Assert.IsTrue(tails.TryTakeFinished(out BoltView done));
                Assert.AreSame(view, done);
                Assert.IsFalse(tails.TryTakeFinished(out _));
                Assert.AreEqual(0, tails.Count);
            }
            finally { Object.DestroyImmediate(view.gameObject); }
        }

        [Test]
        public void Hit_IsShownOnce_WhenViewArrives()
        {
            BoltView view = NewView();
            int shown = 0;
            void Count(BoltHit _) => shown++;
            BoltRequests.HitShown += Count;
            try
            {
                var tails = new BoltTails(4);
                tails.Add(view, float2.zero, new float2(2f, 0f), new Game.Level.ShotPath(float2.zero, 0f, 0f, 3f), 0.1f, default(BoltHit));
                tails.Advance(0.05f);
                Assert.AreEqual(0, shown, "아직 안 닿음");
                tails.Advance(0.06f);
                tails.Advance(0.06f);
                Assert.AreEqual(1, shown);
            }
            finally
            {
                BoltRequests.HitShown -= Count;
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void TakeAll_ReturnsFlyingOnesToo()
        {
            BoltView a = NewView(), b = NewView();
            try
            {
                var tails = new BoltTails(4);
                tails.Add(a, float2.zero, new float2(1f, 0f), new Game.Level.ShotPath(float2.zero, 0f, 0f, 3f), 1f);
                tails.Add(b, float2.zero, new float2(1f, 0f), new Game.Level.ShotPath(float2.zero, 0f, 0f, 3f), 1f);
                int taken = 0;
                while (tails.TryTakeFinished(out _, all: true)) taken++;
                Assert.AreEqual(2, taken);
                Assert.AreEqual(0, tails.Count);
            }
            finally { Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject); }
        }
    }
}
