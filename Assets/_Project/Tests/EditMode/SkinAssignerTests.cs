using Game.Player;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class SkinAssignerTests
    {
        [Test]
        public void FirstPlayer_GetsZero()
        {
            Assert.AreEqual(0, SkinAssigner.PickIndex(new int[0], 2));
        }

        [Test]
        public void SecondPlayer_GetsNextFree()
        {
            Assert.AreEqual(1, SkinAssigner.PickIndex(new[] { 0 }, 2));
        }

        [Test]
        public void Rejoin_FillsTheGap()
        {
            // P1(0)이 나가고 P2(1)만 남은 상태에서 다시 들어오면 0
            Assert.AreEqual(0, SkinAssigner.PickIndex(new[] { 1 }, 2));
        }

        [Test]
        public void AllUsed_WrapsAround()
        {
            Assert.AreEqual(0, SkinAssigner.PickIndex(new[] { 0, 1 }, 2));
            Assert.AreEqual(1, SkinAssigner.PickIndex(new[] { 0, 1, 0 }, 2));
        }

        [Test]
        public void NoSkins_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, SkinAssigner.PickIndex(new int[0], 0));
        }

        [Test]
        public void IgnoresUnassignedMarker()
        {
            // 아직 스킨을 못 받은 플레이어(-1)는 아무 번호도 차지하지 않는다
            Assert.AreEqual(0, SkinAssigner.PickIndex(new[] { -1 }, 2));
        }
    }
}
