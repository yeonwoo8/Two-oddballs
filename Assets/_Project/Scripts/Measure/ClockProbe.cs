using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// <c>NetworkManager.ServerTime</c>이 얼마나 튀는지 잰다. 측정 빌드를 <c>-measure</c>로 실행했을 때만 돌고 로그에 남긴다.
    ///   JUMP: 한 프레임 사이에 (ServerTime − 내 PC 시계) 차이가 크게 바뀜. 음수면 뒤로, 양수면 앞으로.
    ///   WALL: 1초마다 (ServerTime − UTC 시각). 같은 PC에서 게스트 값 − 호스트 값이 양수면 게스트가 서버보다 앞선 것.
    /// 실행: 호스트·게스트 각자 로컬.
    /// </summary>
    public sealed class ClockProbe : MonoBehaviour
    {
        private const double JumpThreshold = 0.05;
        private const float WallLogInterval = 1f;

        private double _previousGap;
        private bool _hasPrevious;
        private float _nextWallLog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-measure") < 0) return;
            var go = new GameObject(nameof(ClockProbe));
            DontDestroyOnLoad(go);
            go.AddComponent<ClockProbe>();
        }

        private void Update()
        {
            NetworkManager net = NetworkManager.Singleton;
            if (net == null || !(net.IsServer || net.IsConnectedClient))
            {
                _hasPrevious = false;
                return;
            }

            double serverTime = net.ServerTime.Time;
            double gap = serverTime - Time.unscaledTimeAsDouble;
            if (_hasPrevious && Math.Abs(gap - _previousGap) > JumpThreshold)
                Log($"JUMP {(net.IsServer ? "host" : "client")} {gap - _previousGap:F3} at {serverTime:F3}");
            _previousGap = gap;
            _hasPrevious = true;

            if (Time.unscaledTime < _nextWallLog) return;
            _nextWallLog = Time.unscaledTime + WallLogInterval;
            double utc = (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
            Log($"WALL {(net.IsServer ? "host" : "client")} {utc:F3} {serverTime - utc:F4} at {serverTime:F3}");
        }

        private static void Log(string line) =>
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "[ClockProbe] {0}", line);
    }
}
