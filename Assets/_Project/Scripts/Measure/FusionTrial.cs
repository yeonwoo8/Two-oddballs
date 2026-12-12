using System;
using System.Collections;
using System.Reflection;
using Game.Combat;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 융합: "승인이 보여서 눌렀는데 일반 탄이 나간" 횟수.
    ///   steady: 둘 다 가만히 조준, 클라가 누름 / sweep: 호스트가 조준을 크게 흔듦 / both: 둘이 같은 순간에 누름.
    /// 결과(사용·거부와 이유)는 서버 로그 <c>[Fusion]</c>을 그대로 남겨 센다.
    /// </summary>
    public static class FusionTrial
    {
        private static readonly float2 CrossPoint = new float2(0f, 3f);
        private const float SweepDegrees = 30f;
        private const float SweepPeriod = 2.2f;

        public static IEnumerator Run(NetworkManager nm, MeasureLog log, PlayerAvatar me)
        {
            bool isHost = nm.IsServer;
            var aim = me.GetComponent<PlayerFusionAim>();
            var shooter = me.GetComponent<PlayerShooter>();
            var random = new Unity.Mathematics.Random(isHost ? 11u : 77u);
            int shots = 0;

            void OnLog(string text, string stack, LogType type)
            {
                if (text.StartsWith("[Fusion]")) log.Row("FUSION", text.Replace(',', ' '));
            }
            void OnSpawn(BoltSpawn s) { if (s.Shooter == nm.LocalClientId) shots++; }
            Application.logMessageReceived += OnLog;
            BoltRequests.SpawnRequested += OnSpawn;

            yield return Phase("steady", 120f, false, !isHost, false);
            yield return Phase("sweep", 180f, isHost, !isHost, false);
            yield return Phase("both", 120f, false, true, true);

            Application.logMessageReceived -= OnLog;
            BoltRequests.SpawnRequested -= OnSpawn;

            IEnumerator Phase(string name, float seconds, bool sweep, bool fires, bool together)
            {
                log.Row("PHASE", name, "begin", nm.ServerTime.Time);
                float end = Time.time + seconds;
                uint handled = 0;
                double pressAt = 0;
                while (Time.time < end)
                {
                    Vector3 p = me.transform.position;
                    float2 direction = math.normalize(CrossPoint - new float2(p.x, p.z));
                    if (sweep) direction = Rotate(direction, SweepDegrees * math.sin(Time.time * 2f * math.PI / SweepPeriod));
                    aim.DebugSetBotAim(true, direction);
                    if (isHost) FillGauge();

                    FusionCoordinator coordinator = FusionCoordinator.Current;
                    if (fires && coordinator != null && coordinator.TryGetApproval(out uint id, out _) && id != handled)
                    {
                        if (pressAt == 0)
                        {
                            // 사람 반응: 보이고 0.15~0.5초 뒤. together는 두 빌드가 이 PC 시계의 같은 짝수 초에 (진짜 같은 순간)
                            pressAt = together ? math.ceil((Clock() + 0.7) / 2.0) * 2.0 : Clock() + random.NextDouble(0.15, 0.5);
                        }
                        else if (Clock() >= pressAt)
                        {
                            handled = id;
                            pressAt = 0;
                            int before = shots;
                            float giveUp = Time.time + 1f;
                            shooter.DebugSetBotFire(true, direction);
                            while (shots == before && Time.time < giveUp) yield return null;
                            shooter.DebugSetBotFire(false, float2.zero);
                            log.Row("PRESS", name, nm.ServerTime.Time, id, shots - before);
                        }
                    }
                    else if (coordinator != null && !coordinator.TryGetApproval(out _, out _)) pressAt = 0; // 누르기 전에 사라짐: 사람도 누르지 않는다
                    yield return null;
                }
                log.Row("PHASE", name, "end", nm.ServerTime.Time);
                aim.DebugSetBotAim(false, float2.zero);
                yield return new WaitForSeconds(5f);
            }
        }

        // 서버: 떠 있는 구체가 없으면 공명을 가득 채운다
        private static void FillGauge()
        {
            ResonanceMeter meter = ResonanceMeter.Current;
            if (meter == null || meter.IsFull || FusionOrb.Active.Count > 0) return;
            var value = (NetworkVariable<int>)typeof(ResonanceMeter).GetField("_value", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(meter);
            value.Value = meter.Max;
        }

        private static double Clock() => (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;

        private static float2 Rotate(float2 v, float degrees)
        {
            math.sincos(math.radians(degrees), out float s, out float c);
            return new float2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
