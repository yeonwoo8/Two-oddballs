using System;
using System.Globalization;
using System.IO;

namespace Game.Measure
{
    /// <summary>측정 결과를 한 줄씩 CSV로 쓴다. 첫 칸은 종류, 둘째 칸은 이 PC 시각(두 프로세스·중계기 공용, 밀리초).</summary>
    public sealed class MeasureLog : IDisposable
    {
        private readonly StreamWriter _writer;

        public MeasureLog(string path) => _writer = new StreamWriter(path, false) { AutoFlush = false };

        public void Row(string kind, params object[] values)
        {
            double unixMs = (DateTime.UtcNow - DateTime.UnixEpoch).TotalMilliseconds;
            _writer.Write(kind);
            _writer.Write(',');
            _writer.Write(unixMs.ToString("F2", CultureInfo.InvariantCulture));
            foreach (object v in values)
            {
                _writer.Write(',');
                _writer.Write(Convert.ToString(v, CultureInfo.InvariantCulture));
            }
            _writer.Write('\n');
        }

        /// <summary>지금까지 쓴 것을 파일로 (중간에 강제 종료될 수 있는 시나리오용).</summary>
        public void Flush() => _writer.Flush();

        public void Dispose() => _writer.Dispose();
    }
}
