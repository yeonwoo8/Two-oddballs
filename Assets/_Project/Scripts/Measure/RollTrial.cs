using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Game.Combat;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 구르기 무적: "게스트 화면에선 무적 중에 맞는 타이밍으로 굴렀는데 서버에선 맞은" 횟수.
    ///   호스트: 자기는 우주선으로 빠지고, 몬스터 1마리가 게스트만 친다. 게스트 체력이 깎이면 HIT, 무적으로 무시하면 DODGE (서버 시각).
    ///          게스트가 죽지 않게 체력을 채운다.
    ///   게스트(봇): 예고를 받으면 내 화면에서 치는 순간보다 lead초(0~0.3, 무적 0.3초 안) 먼저 구른다. ATTEMPT에 치는 서버 시각·lead를 남긴다.
    ///   inplace: 거리 0 (무적 판정만) / away: 몬스터를 옆으로 비껴 4m (사거리 밖으로 빠지는 효과까지)
    /// analyze.py가 ATTEMPT의 치는 시각과 호스트의 HIT·DODGE를 맞춘다.
    /// </summary>
    public static class RollTrial
    {
        private const float PhaseSeconds = 150f;
        private const float MaxLead = 0.3f;
        private const int RefillBelow = 50;

        public static IEnumerator Run(NetworkManager nm, MeasureLog log, PlayerAvatar me)
        {
            if (nm.IsServer) yield return Host(nm, log, me);
            else yield return Guest(nm, log, me);
        }

        // ---------- 호스트 ----------
        private static IEnumerator Host(NetworkManager nm, MeasureLog log, PlayerAvatar me)
        {
            PlayerAvatar guest = null;
            foreach (PlayerAvatar a in PlayerAvatar.All) if (a != me) guest = a;

            // 몬스터는 1마리만, 호스트는 우주선으로 (몬스터가 게스트만 노린다)
            foreach (EnemySpawner s in Object.FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None))
                typeof(EnemySpawner).GetField("_maxAlive", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(s, 1);
            SpawnPoint ship = me.Health.ServerPickShipPoint();
            me.Location.ServerMoveTo(ship.transform.position, ship.transform.rotation, PlayerPlace.InShip);
            MeasureRunner.SetEnemies(true);

            void OnHealth(int previous, int current)
            {
                if (current < previous) log.Row("HIT", nm.ServerTime.Time, previous - current);
                if (current <= RefillBelow) guest.Health.ServerRestoreFull();
            }
            void OnLog(string text, string stack, LogType type)
            {
                if (text.StartsWith("[PlayerHealth]") && text.Contains("무적으로 피함")) log.Row("DODGE", nm.ServerTime.Time);
                if (text.StartsWith("[PlayerRoller]")) log.Row("REJECT", nm.ServerTime.Time, text.Replace(',', ' '));
            }
            guest.Health.HealthChanged += OnHealth;
            Application.logMessageReceived += OnLog;

            // 게스트가 두 단계를 마치고 연결을 끊을 때까지
            log.Row("PHASE", "all", "begin", nm.ServerTime.Time);
            while (nm.ConnectedClientsIds.Count > 1) yield return null;
            log.Row("PHASE", "all", "end", nm.ServerTime.Time);

            guest.Health.HealthChanged -= OnHealth;
            Application.logMessageReceived -= OnLog;
        }

        // ---------- 게스트 ----------
        private static IEnumerator Guest(NetworkManager nm, MeasureLog log, PlayerAvatar me)
        {
            PlayerRoller roller = me.Roller;
            FieldInfo paramsField = typeof(PlayerRoller).GetField("_params", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo stampField = typeof(PlayerRoller).GetField("_lastStamp", BindingFlags.NonPublic | BindingFlags.Instance);
            var original = (RollParams)paramsField.GetValue(roller);
            var random = new Unity.Mathematics.Random(2024u);

            var watched = new HashSet<EnemyAttack>();
            var pending = new List<(double strike, float lead, Enemy enemy)>();
            var seen = new HashSet<double>();
            int side = 1;

            void OnWindup(EnemyAttack attack, double strike)
            {
                if (!seen.Add(strike)) return;
                pending.Add((strike, random.NextFloat(0f, MaxLead), attack.GetComponent<Enemy>()));
            }

            foreach (string phase in new[] { "inplace", "away" })
            {
                float distance = phase == "inplace" ? 0f : original.Distance;
                paramsField.SetValue(roller, new RollParams(distance, original.Duration, original.InvulnerableSeconds, original.Cooldown, original.EndSpeedRatio));
                log.Row("PHASE", phase, "begin", nm.ServerTime.Time);
                pending.Clear();
                float end = Time.time + PhaseSeconds;
                while (Time.time < end)
                {
                    // 새 몬스터의 예고를 듣는다 (몬스터는 1마리, 가끔 새로 남)
                    IReadOnlyList<Enemy> enemies = Enemy.Active;
                    for (int i = 0; i < enemies.Count; i++)
                    {
                        var attack = enemies[i].GetComponent<EnemyAttack>();
                        if (attack == null || !watched.Add(attack)) continue;
                        attack.WindupStarted += strike => OnWindup(attack, strike);
                    }

                    double now = nm.ServerTime.Time;
                    for (int i = pending.Count - 1; i >= 0; i--)
                    {
                        var p = pending[i];
                        if (now < p.strike - p.lead) continue;
                        pending.RemoveAt(i);
                        if (now > p.strike + 0.05) { log.Row("LATE", phase, p.strike, now); continue; } // 예고가 너무 늦게 옴
                        float2 dir = RollDirection(me, p.enemy, ref side);
                        bool started = roller.DebugTryRoll(dir);
                        double stamp = (double)stampField.GetValue(roller);
                        // ATTEMPT, 단계, 치는 서버 시각, 의도한 lead, 실제 lead(치는 시각 − 보낸 시작 시각), 굴렀나
                        log.Row("ATTEMPT", phase, p.strike, p.lead, started ? p.strike - stamp : double.NaN, started ? 1 : 0);
                    }
                    yield return null;
                }
                log.Row("PHASE", phase, "end", nm.ServerTime.Time);
                yield return new WaitForSeconds(3f);
            }
            paramsField.SetValue(roller, original);
            nm.Shutdown(); // 호스트가 끝을 안다
        }

        // 몬스터를 옆으로 비껴 (번갈아 왼쪽·오른쪽 → 제자리 근처에 머문다)
        private static float2 RollDirection(PlayerAvatar me, Enemy enemy, ref int side)
        {
            if (enemy == null) return new float2(1f, 0f);
            Vector3 d = me.transform.position - enemy.transform.position;
            float2 away = math.normalizesafe(new float2(d.x, d.z), new float2(0f, 1f));
            side = -side;
            return new float2(-away.y, away.x) * side;
        }
    }
}
