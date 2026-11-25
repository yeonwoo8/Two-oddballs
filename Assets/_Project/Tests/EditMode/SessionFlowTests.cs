using Game.Net;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class SessionFlowTests
    {
        [Test]
        public void HappyPath_ConnectThenLeave_ReturnsToIdle()
        {
            var flow = new SessionFlow();

            Assert.IsTrue(flow.TryBeginConnect());
            Assert.IsTrue(flow.TryCompleteConnect());
            Assert.AreEqual(SessionPhase.InSession, flow.Phase);

            Assert.IsTrue(flow.TryBeginLeave());
            flow.MarkEnded();
            Assert.AreEqual(SessionPhase.Idle, flow.Phase);
        }

        [Test]
        public void TryBeginConnect_WhileConnecting_Rejected()
        {
            var flow = new SessionFlow();
            flow.TryBeginConnect();

            Assert.IsFalse(flow.TryBeginConnect(), "만들기/참가 버튼 중복 클릭은 무시");
        }

        [Test]
        public void TryBeginConnect_WhileInSession_Rejected()
        {
            var flow = new SessionFlow();
            flow.TryBeginConnect();
            flow.TryCompleteConnect();

            Assert.IsFalse(flow.TryBeginConnect());
        }

        [Test]
        public void Failure_StoresReason_AndAllowsRetry()
        {
            var flow = new SessionFlow();
            flow.TryBeginConnect();

            Assert.IsTrue(flow.TryFailConnect("코드가 없음"));
            Assert.AreEqual(SessionPhase.Failed, flow.Phase);
            Assert.AreEqual("코드가 없음", flow.LastError);

            Assert.IsTrue(flow.TryBeginConnect());
            Assert.IsNull(flow.LastError);
        }

        [Test]
        public void TryCompleteConnect_AfterEnded_Rejected()
        {
            // 연결 중에 세션이 끝난 뒤 늦게 도착한 성공 결과는 반영하지 않는다
            var flow = new SessionFlow();
            flow.TryBeginConnect();
            flow.MarkEnded("시간 초과");

            Assert.IsFalse(flow.TryCompleteConnect());
            Assert.AreEqual(SessionPhase.Failed, flow.Phase);
        }

        [Test]
        public void MarkEnded_WithReason_WhileInSession_GoesFailed()
        {
            var flow = new SessionFlow();
            flow.TryBeginConnect();
            flow.TryCompleteConnect();

            flow.MarkEnded("호스트가 나감");

            Assert.AreEqual(SessionPhase.Failed, flow.Phase);
            Assert.AreEqual("호스트가 나감", flow.LastError);
        }

        [Test]
        public void TryBeginLeave_WhenIdle_Rejected()
        {
            Assert.IsFalse(new SessionFlow().TryBeginLeave());
        }

        [Test]
        public void PhaseChanged_ReportsPreviousAndNext()
        {
            var flow = new SessionFlow();
            SessionPhase from = default, to = default;
            flow.PhaseChanged += (p, n) => { from = p; to = n; };

            flow.TryBeginConnect();

            Assert.AreEqual(SessionPhase.Idle, from);
            Assert.AreEqual(SessionPhase.Connecting, to);
        }
    }
}
