using System.Text;

namespace Game.Net
{
    /// <summary>
    /// 세션 참가 코드 입력 정규화·검증. 사람이 친 코드(소문자, 공백, 하이픈)를 서비스가 받는 형식으로 바꾼다.
    /// 실행: 참가하려는 클라이언트 로컬. 순수 C#.
    /// </summary>
    public static class JoinCode
    {
        /// <summary>Multiplayer Services 세션 코드 길이 (영문 대문자 + 숫자).</summary>
        public const int Length = 6;

        /// <summary>
        /// 공백·하이픈을 지우고 대문자로 바꾼 뒤, 형식이 맞으면 true와 정규화된 코드를 돌려준다.
        /// </summary>
        public static bool TryNormalize(string input, out string code)
        {
            code = null;
            if (string.IsNullOrEmpty(input)) return false;

            var builder = new StringBuilder(Length);
            foreach (char raw in input)
            {
                if (char.IsWhiteSpace(raw) || raw == '-') continue;

                char c = char.ToUpperInvariant(raw);
                bool isAlphaNumeric = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
                if (!isAlphaNumeric) return false;

                builder.Append(c);
                if (builder.Length > Length) return false;
            }

            if (builder.Length != Length) return false;

            code = builder.ToString();
            return true;
        }
    }
}
