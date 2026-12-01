using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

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

        private const int PublishAttempts = 3;
        private const int PublishRetryDelayMs = 30;

        /// <summary>
        /// 호스트가 코드를 올린다 (같은 파일을 제자리에서 덮어쓴다). 실패하면 false — 예외를 던지지 않는다.
        /// 예전에는 "임시 파일 → 기존 파일 삭제 → 이름 바꾸기"였는데, 윈도우는 다른 인스턴스가 읽는 중인 파일을 지울 수 없어
        /// 그 순간 예외로 게시가 통째로 실패했다. 지금은 지우지 않고 덮어쓰며, 읽는 쪽도 쓰기를 막지 않는 공유 모드로 연다.
        /// 덮어쓰는 도중 읽힌 반쪽 내용은 <see cref="TryParse"/>가 걸러내고 다음 폴링에서 다시 읽는다.
        /// </summary>
        public bool Publish(string code, DateTime writtenAtUtc)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Format(code, writtenAtUtc));
            for (int attempt = 0; attempt < PublishAttempts; attempt++)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
                    using (var stream = new FileStream(_filePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                        stream.Write(bytes, 0, bytes.Length);
                    return true;
                }
                catch (IOException)
                {
                    if (attempt < PublishAttempts - 1) Thread.Sleep(PublishRetryDelayMs); // 디버그 전용, 아주 짧게
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            }
            return false;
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
                // 호스트의 덮어쓰기를 막지 않는 공유 모드로 읽는다
                using (var stream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    content = reader.ReadToEnd();
            }
            catch (IOException)
            {
                return false; // 호스트가 쓰는 중. 다음 폴링에서 다시 읽는다.
            }
            catch (UnauthorizedAccessException)
            {
                return false;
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
