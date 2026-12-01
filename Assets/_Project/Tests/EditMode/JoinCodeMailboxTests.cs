using System;
using System.IO;
using Game.Net;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class JoinCodeMailboxTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);

        private string _dir;
        private JoinCodeMailbox _mailbox;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "JoinCodeMailboxTests-" + Guid.NewGuid().ToString("N"));
            _mailbox = new JoinCodeMailbox(Path.Combine(_dir, "code.txt"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void Read_WithoutFile_ReturnsFalse()
        {
            Assert.IsFalse(_mailbox.TryRead(DateTime.MinValue, out _, out _));
        }

        [Test]
        public void PublishThenRead_ReturnsSameCodeAndTime()
        {
            _mailbox.Publish("ABC123", T0);

            Assert.IsTrue(_mailbox.TryRead(T0.AddSeconds(-1), out string code, out DateTime writtenAt));
            Assert.AreEqual("ABC123", code);
            Assert.AreEqual(T0, writtenAt);
        }

        [Test]
        public void Read_CodeNotNewerThanThreshold_IsRejected()
        {
            _mailbox.Publish("ABC123", T0);

            // 같은 시각(이미 시도한 코드)이나 더 오래된 코드는 받지 않는다
            Assert.IsFalse(_mailbox.TryRead(T0, out _, out _));
            Assert.IsFalse(_mailbox.TryRead(T0.AddSeconds(5), out _, out _));
        }

        [Test]
        public void Publish_Overwrites_PreviousCode()
        {
            _mailbox.Publish("AAAAAA", T0);
            _mailbox.Publish("BBBBBB", T0.AddSeconds(10));

            Assert.IsTrue(_mailbox.TryRead(T0, out string code, out _));
            Assert.AreEqual("BBBBBB", code);
        }

        [Test]
        public void Clear_RemovesCode()
        {
            _mailbox.Publish("ABC123", T0);
            _mailbox.Clear();

            Assert.IsFalse(_mailbox.TryRead(DateTime.MinValue, out _, out _));
        }

        [Test]
        public void Clear_WithoutFile_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => _mailbox.Clear());
        }

        [TestCase("")]
        [TestCase("ABC123")]                 // 시각 없음
        [TestCase("ABC12\n123")]             // 코드 길이 틀림
        [TestCase("ABC123\nnot-a-number")]
        [TestCase("ABC!23\n638000000000000000")]
        public void TryParse_Malformed_ReturnsFalse(string content)
        {
            Assert.IsFalse(JoinCodeMailbox.TryParse(content, DateTime.MinValue, out _, out _));
        }

        [Test]
        public void Publish_WhileAnotherInstanceIsReading_Succeeds()
        {
            // 윈도우: 클라가 파일을 열고 읽는 순간 호스트가 게시해도 예외 없이 성공해야 한다 (예전엔 삭제에서 실패)
            Assert.IsTrue(_mailbox.Publish("AAAAAA", T0));
            using (new FileStream(_mailbox.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                Assert.IsTrue(_mailbox.Publish("BBBBBB", T0.AddSeconds(5)), "읽는 중에도 덮어쓰기");
            }
            Assert.IsTrue(_mailbox.TryRead(T0, out string code, out _));
            Assert.AreEqual("BBBBBB", code);
        }

        [Test]
        public void Read_WhileHostIsWriting_DoesNotThrow()
        {
            Assert.IsTrue(_mailbox.Publish("AAAAAA", T0));
            using (new FileStream(_mailbox.FilePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
            {
                Assert.DoesNotThrow(() => _mailbox.TryRead(DateTime.MinValue, out _, out _));
            }
        }

        [Test]
        public void TryParse_NormalizesLowercaseAndCrLf()
        {
            string content = "abc123\r\n" + T0.Ticks;

            Assert.IsTrue(JoinCodeMailbox.TryParse(content, DateTime.MinValue, out string code, out _));
            Assert.AreEqual("ABC123", code);
        }
    }
}
