using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Game.Combat;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 포트폴리오 수치 측정. 측정용 빌드를 <c>-measure host|client|perf</c>로 실행했을 때만 돈다 (일반 빌드에는 이 어셈블리가 없다).
    /// 세션·Relay 대신 로컬 주소로 바로 붙고, 지연·손실은 두 빌드 사이의 UDP 중계기(Tools/measure)가 넣는다.
    /// 조준·사격은 테스트 봇 입력을 쓰므로 예측·검증·명중은 사람이 쏠 때와 같은 경로를 지난다.
    /// 실행: 호스트 빌드와 클라 빌드가 각자 자기 화면을 파일로 기록한다.
    /// </summary>
    public sealed class MeasureRunner : MonoBehaviour
    {
        private const float StartTimeout = 60f;

        private NetworkManager _nm;
        private MeasureLog _log;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Arg("-measure") == null) return;
            var go = new GameObject("MeasureRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<MeasureRunner>();
        }

        private static string Arg(string name, string fallback = null)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }

        private IEnumerator Start()
        {
            string role = Arg("-measure");
            _log = new MeasureLog(Arg("-mout", role + ".csv"));
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = role == "perf" ? -1 : 60;

            _nm = NetworkManager.Singleton;
            var transport = (UnityTransport)_nm.NetworkConfig.NetworkTransport;
            transport.SetConnectionData("127.0.0.1", ushort.Parse(Arg("-mport", "7777")));
            if (Arg("-mscenario") == "rejoin")
            {
                yield return RejoinTrial.Run(_nm, _log, role == "host", Arg("-mjoin") == "again", Arg("-mcode"));
                Finish("ok");
                yield break;
            }
            if (Arg("-mscenario") == "join")
            {
                yield return JoinTrial.Run(_nm, _log, role == "host", Arg("-mjoin", "travel"), double.Parse(Arg("-mstart"), CultureInfo.InvariantCulture),
                    double.Parse(Arg("-moffset", "0"), CultureInfo.InvariantCulture));
                Finish("ok");
                yield break;
            }
            bool started = role == "client" ? _nm.StartClient() : _nm.StartHost();
            if (!started) { Finish("start failed"); yield break; }

            int players = role == "perf" ? 1 : 2;
            float deadline = Time.realtimeSinceStartup + StartTimeout;
            while (PlayerAvatar.All.Count < players || PlanetGround.Current == null || _nm.LocalClient?.PlayerObject == null)
            {
                if (Time.realtimeSinceStartup > deadline) { Finish("timeout: players=" + PlayerAvatar.All.Count); yield break; }
                yield return null;
            }

            if (_nm.IsServer)
            {
                yield return new WaitForSeconds(4f); // 클라도 행성 로딩을 끝낼 시간
                SetEnemies(false);
                foreach (PlayerAvatar avatar in PlayerAvatar.All)
                    avatar.Location.ServerMoveTo(PlanetGround.PointAbove(StartSpot(avatar.OwnerClientId), 0f), Quaternion.identity, PlayerPlace.OnPlanet);
            }

            PlayerAvatar me = _nm.LocalClient.PlayerObject.GetComponent<PlayerAvatar>();
            while (me.Location.Place != PlayerPlace.OnPlanet) yield return null;

            switch (Arg("-mscenario", "bolts"))
            {
                case "bolts": yield return BoltTrial.Run(_nm, _log, me); break;
                case "fusion": yield return FusionTrial.Run(_nm, _log, me); break;
                case "roll": yield return RollTrial.Run(_nm, _log, me); break;
                case "pet": yield return PetTrial.Run(_nm, _log, me); break;
                case "perf": yield return BoltPerf.Run(_log, me); break;
                case "play": // 사람이 직접: 봇 없이 몬스터만 켜고 창을 닫을 때까지 둔다
                    if (_nm.IsServer) SetEnemies(true);
                    while (_nm.IsListening) yield return null;
                    break;
            }
            Finish("ok");
        }

        /// <summary>두 사람이 서는 자리 (Y1, 서로 떨어져 조준선이 교차하는 배치).</summary>
        public static float2 StartSpot(ulong clientId) => new float2(clientId == 0 ? 5f : -5f, -6f);

        /// <summary>서버: 잡몹을 켜고 끈다 (엘리트는 늘 끔). 끌 때는 남은 몬스터도 치운다.</summary>
        public static void SetEnemies(bool on)
        {
            foreach (EnemySpawner spawner in FindObjectsByType<EnemySpawner>(FindObjectsSortMode.None))
                spawner.enabled = on && spawner.name == "EnemySpawner";
            if (on) return;
            foreach (Enemy enemy in new List<Enemy>(Enemy.Active)) enemy.NetworkObject.Despawn();
        }

        private void Finish(string result)
        {
            _log.Row("END", result);
            _log.Dispose();
            Application.Quit();
        }
    }
}
