using Game.UI;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class LoadingGateTests
    {
        [Test]
        public void Menu_Idle_Hidden() =>
            Assert.IsFalse(LoadingGate.ShouldShow(isConnecting: false, isNetworkRunning: false, isLocalPlayerReady: false));

        [Test]
        public void Connecting_Shown() =>
            Assert.IsTrue(LoadingGate.ShouldShow(true, false, false));

        [Test]
        public void Connected_ButNoCharacterYet_StillShown()
        {
            // 세션은 붙었지만 씬 동기화·스폰이 아직: 이 구간이 "깨져 보이던" 곳
            Assert.IsTrue(LoadingGate.ShouldShow(false, true, false));
        }

        [Test]
        public void CharacterReady_Hidden() =>
            Assert.IsFalse(LoadingGate.ShouldShow(false, true, true));

        [Test]
        public void ConnectFailed_Hidden()
        {
            // 실패하면 바로 메뉴가 보여야 한다 (로딩 화면에 갇히지 않음)
            Assert.IsFalse(LoadingGate.ShouldShow(false, false, false));
        }
    }
}
