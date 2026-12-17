using System.Collections;
using Game.Combat;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 탄 예측 오차와 전송량: 쉬기 → 클라 사격 → 호스트 사격 → 몬스터에게 사격.
    /// 두 빌드가 같은 탄을 각자 어디로 그렸는지 프레임마다 남기고, 비교는 파이썬이 한다.
    /// </summary>
    public static class BoltTrial
    {
        private const float TurnDegreesPerSecond = 37f;

        public static IEnumerator Run(NetworkManager nm, MeasureLog log, PlayerAvatar me)
        {
            var probe = new BoltProbe();
            var shooter = me.GetComponent<PlayerShooter>();
            var transport = (UnityTransport)nm.NetworkConfig.NetworkTransport;
            void OnSpawn(BoltSpawn s) => log.Row("SPAWN", nm.ServerTime.Time, s.Shooter, s.ShotId, s.CatchUpTicks, s.Origin.x, s.Origin.y, s.Direction.x, s.Direction.y);
            void OnHit(BoltHit h) => log.Row("HIT", nm.ServerTime.Time, h.Shooter, h.ShotId, h.Point.x, h.Point.z);
            void OnRemove(ulong who, ushort id) => log.Row("REMOVE", nm.ServerTime.Time, who, id);
            void OnDied(Enemy e, float fallDelay) => log.Row("DIED", nm.ServerTime.Time, fallDelay);
            Enemy.LocalDied += OnDied;
            BoltRequests.SpawnRequested += OnSpawn;
            BoltRequests.HitSimulated += OnHit;
            BoltRequests.RemoveRequested += OnRemove;

            bool isHost = nm.IsServer;
            yield return Phase("settle", 6f, false, false);
            yield return Phase("idle", 20f, false, false);
            yield return Phase("gap", 2f, false, false);
            // 방향 고정: 몸이 돌지 않아 NetworkTransform이 조용하다 → 늘어난 바이트 = 발사 이벤트
            yield return Phase("client_fire_still", 40f, !isHost, false, true);
            yield return Phase("gap", 4f, false, false);
            yield return Phase("host_fire_still", 40f, isHost, false, true);
            yield return Phase("gap", 4f, false, false);
            yield return Phase("client_fire", 40f, !isHost, false);
            yield return Phase("gap", 4f, false, false);
            yield return Phase("host_fire", 40f, isHost, false);
            if (isHost) MeasureRunner.SetEnemies(true);
            yield return Phase("gap", 6f, false, false);
            yield return Phase("enemies", 90f, !isHost, true);
            yield return Phase("gap", 4f, false, false);

            Enemy.LocalDied -= OnDied;
            BoltRequests.SpawnRequested -= OnSpawn;
            BoltRequests.HitSimulated -= OnHit;
            BoltRequests.RemoveRequested -= OnRemove;

            IEnumerator Phase(string name, float seconds, bool fire, bool atEnemies, bool still = false)
            {
                log.Row("PHASE", name, "begin", nm.ServerTime.Time);
                float end = Time.time + seconds;
                float nextSecond = 0f;
                while (Time.time < end)
                {
                    float2 direction = float2.zero;
                    bool shoot = fire && (atEnemies ? TryNearest(me, out direction) : still ? Fixed(out direction) : Turning(out direction));
                    shooter.DebugSetBotFire(shoot, direction);

                    if (Time.time >= nextSecond)
                    {
                        nextSecond = Time.time + 1f;
                        if (isHost)
                            foreach (PlayerAvatar p in PlayerAvatar.All) p.Health.ServerRestoreFull();
                        else
                            log.Row("RTT", transport.GetCurrentRtt(NetworkManager.ServerClientId), 1f / Time.smoothDeltaTime);
                    }
                    yield return new WaitForEndOfFrame();
                    for (int i = 0; i < probe.Count; i++)
                    {
                        probe.Read(i, out ulong who, out ushort id, out float2 at);
                        float2 shown = probe.Shown(i);
                        log.Row("POS", nm.ServerTime.Time, who, id, at.x, at.y, shown.x, shown.y);
                    }
                }
                shooter.DebugSetBotFire(false, float2.zero);
                log.Row("PHASE", name, "end", nm.ServerTime.Time);
            }
        }

        private static bool Turning(out float2 direction)
        {
            math.sincos(math.radians(Time.time * TurnDegreesPerSecond), out float s, out float c);
            direction = new float2(s, c);
            return true;
        }

        private static bool Fixed(out float2 direction)
        {
            direction = new float2(0f, -1f);
            return true;
        }

        private static bool TryNearest(PlayerAvatar me, out float2 direction)
        {
            Vector3 p = me.transform.position;
            var here = new float2(p.x, p.z);
            float best = float.MaxValue;
            direction = float2.zero;
            foreach (IBoltTarget t in BoltTargets.All)
            {
                if (!t.IsBoltTargetActive) continue;
                float2 to = t.BoltTargetPosition - here;
                float d = math.lengthsq(to);
                if (d >= best || d < 0.01f) continue;
                best = d;
                direction = to;
            }
            return best < 18f * 18f;
        }
    }
}
