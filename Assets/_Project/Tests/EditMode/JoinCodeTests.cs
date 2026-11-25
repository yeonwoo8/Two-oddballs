using Game.Net;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class JoinCodeTests
    {
        [TestCase("ABC123", "ABC123")]
        [TestCase("abc123", "ABC123")]
        [TestCase("  abc 123 ", "ABC123")]
        [TestCase("ABC-123", "ABC123")]
        public void TryNormalize_ValidInput_ReturnsUpperCode(string input, string expected)
        {
            Assert.IsTrue(JoinCode.TryNormalize(input, out string code));
            Assert.AreEqual(expected, code);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("ABC12")]      // 짧음
        [TestCase("ABC1234")]    // 김
        [TestCase("ABC12!")]     // 허용 안 되는 문자
        [TestCase("가나다라마바")] // 영숫자 아님
        public void TryNormalize_InvalidInput_ReturnsFalse(string input)
        {
            Assert.IsFalse(JoinCode.TryNormalize(input, out string code));
            Assert.IsNull(code);
        }
    }
}
