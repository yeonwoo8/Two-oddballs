using Game.Net;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>접속과 씬 교체가 겹치지 않는가.</summary>
    public sealed class JoinGateTests
    {
        private JoinGate _gate;

        [SetUp]
        public void SetUp() => _gate = new JoinGate();

        [Test]
        public void Quiet_AdmitsRightAway_AndCountsAsJoining()
        {
            Assert.IsTrue(_gate.TryAdmit(1));
            Assert.IsTrue(_gate.IsAnyoneJoining, "씬을 다 받을 때까지는 들어오는 중");
        }

        [Test]
        public void DuringSceneChange_Waits_ThenAdmits()
        {
            _gate.BeginSceneChange();
            Assert.IsFalse(_gate.TryAdmit(1));
            Assert.IsFalse(_gate.IsAnyoneJoining, "기다리는 사람 때문에 씬 교체가 멈추면 서로 기다리다 갇힌다");
            _gate.EndSceneChange();
            Assert.IsTrue(_gate.TryAdmit(1));
        }

        [Test]
        public void JoinerStaysCounted_WhenSceneChangeBegins()
        {
            _gate.TryAdmit(1);
            _gate.BeginSceneChange();
            Assert.IsTrue(_gate.IsAnyoneJoining, "이 사람이 다 들어온 뒤 행성을 내린다");
            _gate.Settle(1);
            Assert.IsFalse(_gate.IsAnyoneJoining);
            Assert.IsTrue(_gate.IsChangingScenes);
        }

        [Test]
        public void Settle_OnlyRemovesThatClient()
        {
            _gate.TryAdmit(1);
            _gate.TryAdmit(2);
            _gate.Settle(1);
            _gate.Settle(7); // 모르는 번호는 무시
            Assert.IsTrue(_gate.IsAnyoneJoining);
        }

        [Test]
        public void Reset_OpensTheGate()
        {
            _gate.TryAdmit(1);
            _gate.BeginSceneChange();
            _gate.Reset();
            Assert.IsFalse(_gate.IsAnyoneJoining);
            Assert.IsTrue(_gate.TryAdmit(2));
        }
    }
}
