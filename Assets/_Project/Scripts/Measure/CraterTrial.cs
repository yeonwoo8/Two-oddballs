using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 두 화면의 땅이 같은지 확인. 측정용 빌드를 <c>-mcrater host|client -mport N -mout 파일</c>로 실행했을 때만 돈다.
    ///   호스트: 혼자 있을 때 몇 개 파고(클라에게는 늦은 접속), 클라가 들어온 뒤 더 판다
    ///   둘 다: 다 파이면 땅을 격자로 훑어 충돌 높이와 공식 높이를 기록한다 → 두 파일을 비교
    /// 실행: 호스트 빌드와 클라 빌드.
    /// </summary>
    public sealed class CraterTrial : MonoBehaviour
    {
        private const int Before = 12, After = 12;
        private const float Timeout = 60f;

        private readonly List<float> _frames = new List<float>();
        private MeasureLog _log;
        private float _watchUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Arg("-mcrater") == null) return;
            var go = new GameObject("CraterTrial");
            DontDestroyOnLoad(go);
            go.AddComponent<CraterTrial>();
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private IEnumerator Start()
        {
            bool host = Arg("-mcrater") == "host";
            _log = new MeasureLog(Arg("-mout"));
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            NetworkManager nm = NetworkManager.Singleton;
            ((UnityTransport)nm.NetworkConfig.NetworkTransport).SetConnectionData("127.0.0.1", ushort.Parse(Arg("-mport")));
            if (!(host ? nm.StartHost() : nm.StartClient())) { Quit("start failed"); yield break; }

            yield return WaitFor(() => CraterSync.Current != null && PlanetGround.Current != null && nm.LocalClient?.PlayerObject != null);
            CraterSync sync = CraterSync.Current;
            _log.Row("READY", sync.Count);
            PlanetGround.Current.Dug += c =>
            {
                _log.Row("DUG", c.Center.x, c.Center.y, c.Depth);
                _watchUntil = Time.realtimeSinceStartup + 0.1f;
            };

            if (host)
            {
                yield return new WaitForSeconds(2f);
                yield return DigSome(sync, 1, Before);
                _log.Row("WAITING", sync.Count);
                yield return WaitFor(() => PlayerAvatar.All.Count == 2);
                yield return new WaitForSeconds(5f);
                yield return DigSome(sync, 2, Before + After);
            }
            yield return WaitFor(() => sync.Count == Before + After);
            yield return new WaitForSeconds(1.5f);
            Dump();
            if (host) yield return new WaitForSeconds(6f);
            Quit("ok");
        }

        private static IEnumerator DigSome(CraterSync sync, uint seed, int until)
        {
            var rng = new Unity.Mathematics.Random(seed);
            while (sync.Count < until)
            {
                sync.ServerDig(rng.NextFloat2Direction() * rng.NextFloat(2f, 27f));
                yield return new WaitForSeconds(0.25f);
            }
        }

        private IEnumerator WaitFor(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + Timeout;
            while (!ready())
            {
                if (Time.realtimeSinceStartup > deadline) { Quit("timeout"); yield break; }
                yield return null;
            }
        }

        private void Update()
        {
            if (_log == null) return;
            if (Time.realtimeSinceStartup < _watchUntil) _log.Row("DIGFRAME", Time.unscaledDeltaTime * 1000f);
            else _frames.Add(Time.unscaledDeltaTime * 1000f);
        }

        private void Dump()
        {
            for (float x = -29f; x <= 29f; x += 1f)
                for (float z = -29f; z <= 29f; z += 1f)
                {
                    var p = new float2(x, z);
                    if (math.length(p) > 29f) continue;
                    float collider = float.NaN;
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 60f))
                        if (hit.collider.name == "GroundChunk") collider = hit.point.y;
                    _log.Row("GROUND", x, z, collider.ToString("R", CultureInfo.InvariantCulture), PlanetGround.HeightAt(p).ToString("R", CultureInfo.InvariantCulture));
                }
            _frames.Sort();
            _log.Row("FRAMES", _frames[_frames.Count / 2], _frames[(int)(_frames.Count * 0.99f)]);
        }

        private void Quit(string result)
        {
            _log.Row("END", result);
            _log.Dispose();
            _log = null;
            Application.Quit();
        }
    }
}
