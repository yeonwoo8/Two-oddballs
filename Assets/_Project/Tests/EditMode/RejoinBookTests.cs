using Game.Net;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class RejoinBookTests
    {
        private const ulong Host = 0;
        private RejoinBook<int> _book;

        [SetUp]
        public void SetUp()
        {
            _book = new RejoinBook<int>(Host);
            _book.Enter(Host, "host", out _);
        }

        [Test, Policy("SESSION-01")]
        public void SamePlayer_WithNewClientId_GetsStateBack_Once()
        {
            Assert.IsFalse(_book.Enter(1, "guest", out _));
            _book.Save("guest", 77);
            _book.Leave(1);

            Assert.IsFalse(_book.Enter(2, "guest", out _), "이미 나간 연결은 끊을 것이 없다");
            Assert.IsTrue(_book.TryTake(_book.IdOf(2), out int state));
            Assert.AreEqual(77, state);
            Assert.IsFalse(_book.TryTake("guest", out _), "두 번 받으면 복사가 된다");
        }

        [Test, Policy("SESSION-02")]
        public void OtherPlayer_OrNoId_StartsFresh()
        {
            _book.Save("guest", 77);
            _book.Enter(1, "someone", out _);
            Assert.IsFalse(_book.TryTake(_book.IdOf(1), out _));
            _book.Enter(2, "", out _);
            Assert.IsNull(_book.IdOf(2));
            Assert.IsFalse(_book.TryTake(null, out _));
        }

        [Test, Policy("SESSION-05")]
        public void StaleConnection_IsReported_AndItsLateLeaveKeepsNewOne()
        {
            _book.Enter(1, "guest", out _);
            Assert.IsTrue(_book.Enter(2, "guest", out ulong stale));
            Assert.AreEqual(1, stale);
            _book.Leave(1);
            Assert.AreEqual("guest", _book.IdOf(2));
        }

        [Test, Policy("SESSION-06")]
        public void HostId_CannotBeTaken()
        {
            Assert.IsFalse(_book.Enter(1, "host", out _));
            Assert.IsNull(_book.IdOf(1));
            Assert.AreEqual("host", _book.IdOf(Host));
        }

        [Test, Policy("SESSION-07")]
        public void Clear_ForgetsEveryone()
        {
            _book.Save("guest", 77);
            _book.Clear();
            Assert.IsFalse(_book.TryTake("guest", out _));
            Assert.IsNull(_book.IdOf(Host));
        }
    }
}
