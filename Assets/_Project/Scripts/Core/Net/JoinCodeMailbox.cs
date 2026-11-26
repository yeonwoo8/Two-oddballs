using System;
using System.Globalization;
using System.IO;

namespace Game.Net
{
    /// <summary>
    /// 같은 PC의 여러 인스턴스(MPPM 메인 에디터 ↔ 가상 플레이어)가 참가 코드를 주고받는 파일 우편함.
    /// 내용은 "코드\n작성시각(UTC ticks)". 작성 시각으로 지난 실행의 오래된 코드를 걸러낸다.
    /// 실행: 디버그 전용, 각 인스턴스 로컬. 순수 C# (System.IO만 사용).
    /// </summary>
    public sealed class JoinCodeMailbox
    {
        private readonly string _filePath;

        public JoinCodeMailbox(string filePath)
        {
            _filePath = filePath;
        }

        public string FilePath => _filePath;

        /// <summary>호스트가 코드를 올린다. 같은 파일을 덮어쓴다.</summary>
        public void Publish(string code, DateTime writtenAtUtc)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
            // 쓰는 도중 읽히지 않게 임시 파일에 쓰고 교체
            string temp = _filePath + ".tmp";
            File.WriteAllText(temp, Format(code, writtenAtUtc));
            if (File.Exists(_filePath)) File.Delete(_filePath);
            File.Move(temp, _filePath);
        }

        /// <summary>notBeforeUtc보다 늦게(초과) 쓰인 유효한 코드가 있으면 true.</summary>
        public bool TryRead(DateTime notBeforeUtc, out string code, out DateTime writtenAtUtc)
        {
            code = null;
            writtenAtUtc = default;
            if (!File.Exists(_filePath)) return false;

            string content;
            try
            {
                content = File.ReadAllText(_filePath);
            }
            catch (IOException)
            {
                return false; // 호스트가 쓰는 중. 다음 폴링에서 다시 읽는다.
            }

            return TryParse(content, notBeforeUtc, out code, out writtenAtUtc);
        }

        /// <summary>우편함을 비운다. 호스트가 시작·종료할 때 지난 코드를 지우는 용도.</summary>
        public void Clear()
        {
            try
            {
                if (File.Exists(_filePath)) File.Delete(_filePath);
            }
            catch (IOException)
            {
                // 다른 인스턴스가 읽는 중이면 무시. 작성 시각 필터가 오래된 코드를 막는다.
            }
        }

        public static string Format(string code, DateTime writtenAtUtc) =>
            code + "\n" + writtenAtUtc.Ticks.ToString(CultureInfo.InvariantCulture);

        /// <summary>파일 내용을 해석한다. 형식이 틀리거나 오래된 코드면 false.</summary>
        public static bool TryParse(string content, DateTime notBeforeUtc, out string code, out DateTime writtenAtUtc)
        {
            code = null;
            writtenAtUtc = default;
            if (string.IsNullOrEmpty(content)) return false;

            string[] lines = content.Split('\n');
            if (lines.Length < 2) return false;
            if (!JoinCode.TryNormalize(lines[0].Trim(), out string normalized)) return false;
            if (!long.TryParse(lines[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)) return false;
            if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks) return false;

            var writtenAt = new DateTime(ticks, DateTimeKind.Utc);
            if (writtenAt <= notBeforeUtc) return false;

            code = normalized;
            writtenAtUtc = writtenAt;
            return true;
        }
    }
}
