using Game.Ship;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class EngineFeedRulesTests
    {
        [Test]
        public void FirstGem_GoesIn_TheMomentYouPress() =>
            Assert.AreEqual(1, EngineFeedRules.DueSince(5.0, 5.0, 10f));

        [Test]
        public void TenPerSecond_AfterOneSecond_ElevenTotal() =>
            Assert.AreEqual(11, EngineFeedRules.DueSince(5.0, 6.0, 10f));

        [Test]
        public void BeforeStart_Nothing() =>
            Assert.AreEqual(0, EngineFeedRules.DueSince(5.0, 4.9, 10f));

        [TestCase(144)]
        [TestCase(20)]
        public void SameTotal_AtAnyFrameRate(int fps)
        {
            // 프레임마다 "아직 안 넣은 만큼"만 넣으면 프레임 속도와 무관하게 같은 개수
            double start = 0.0;
            int fed = 0;
            for (int frame = 0; frame <= fps * 2; frame++)
            {
                double now = start + frame / (double)fps;
                fed += EngineFeedRules.DueSince(start, now, 10f) - fed;
            }
            Assert.AreEqual(21, fed);
        }

        [Test]
        public void Accept_LimitedByInventory() =>
            Assert.AreEqual(3, EngineFeedRules.Accept(5, 3, 10, 100));

        [Test]
        public void Accept_LimitedByRoomLeft() =>
            Assert.AreEqual(2, EngineFeedRules.Accept(5, 40, 98, 100));

        [Test]
        public void Accept_FullGauge_Zero() =>
            Assert.AreEqual(0, EngineFeedRules.Accept(5, 40, 100, 100));

        [Test]
        public void Accept_NoGems_Zero() =>
            Assert.AreEqual(0, EngineFeedRules.Accept(5, 0, 10, 100));

        [Test]
        public void CanLaunch_OnlyWhenFull_AndEveryoneAboard()
        {
            Assert.IsTrue(EngineFeedRules.CanLaunch(100, 100, 2, 0));
            Assert.IsFalse(EngineFeedRules.CanLaunch(99, 100, 2, 0), "덜 참");
            Assert.IsFalse(EngineFeedRules.CanLaunch(100, 100, 2, 1), "한 명이 아직 행성");
            Assert.IsFalse(EngineFeedRules.CanLaunch(100, 100, 0, 0), "플레이어 없음");
        }
    }
}
