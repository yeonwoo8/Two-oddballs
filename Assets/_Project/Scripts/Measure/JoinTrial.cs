using System;
using System.Collections;
using System.Reflection;
using Game.Level;
using Game.Player;
using Game.Ship;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Measure
{
    /// <summary>
    /// 호스트가 씬을 바꾸는 도중에 클라가 접속하면 제대로 들어오나.
    ///   boot: 호스트가 막 시작해 Ship·Y1을 올리는 중 / travel: 행성 이동(Y1 내리고 Y2 올리기) 중.
    /// 두 빌드가 약속한 PC 시각(-mstart, unix ms)에 맞춰 움직이고, 0.5초마다 자기 씬·사람 수를 남긴다.
    /// </summary>
    public static class JoinTrial
    {
        private const double WatchMs = 25000;
        private const float EngineSide = 1.8f;

        public static IEnumerator Run(NetworkManager nm, MeasureLog log, bool host, string when, double startMs, double offsetMs)
        {
            void OnLog(string text, string stack, LogType type)
            {
                if (type == LogType.Exception || type == LogType.Error) log.Row("ERROR", text.Replace(',', ' ').Replace('\n', ' '));
            }
            void OnTravel(TravelPhase p) => log.Row("TRAVEL", p);
            Application.logMessageReceived += OnLog;

            if (!host)
            {
                while (Now < startMs + offsetMs) yield return null;
                nm.StartClient();
                log.Row("CONNECT", offsetMs);
            }
            else if (when == "boot")
            {
                while (Now < startMs) yield return null;
                nm.StartHost();
            }
            else
            {
                nm.StartHost();
                while (PlanetGround.Current == null || nm.LocalClient?.PlayerObject == null || PlanetTravel.Current == null) yield return null;
                PlanetTravel.PhaseChanged += OnTravel;
                double launchAt = startMs - ShipEngine.Current.Settings.CountdownSeconds * 1000.0;
                while (Now < launchAt - 1000) yield return null;
                ShipEngine engine = ShipEngine.Current;
                var gauges = (NetworkList<int>)typeof(ShipEngine).GetField("_gauges", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(engine);
                gauges[0] = engine.Required;
                PlayerAvatar me = nm.LocalClient.PlayerObject.GetComponent<PlayerAvatar>();
                me.Location.ServerMoveTo(engine.transform.position + new Vector3(EngineSide, 0.05f, -1.5f), Quaternion.identity, PlayerPlace.InShip);
                while (Now < launchAt) yield return null;
                log.Row("LAUNCH", PlanetTravel.Current.ServerTryLaunch(me));
            }

            while (Now < startMs + WatchMs)
            {
                string scenes = "";
                for (int i = 0; i < SceneManager.sceneCount; i++) scenes += SceneManager.GetSceneAt(i).name + "+";
                log.Row("STATE", Now - startMs, scenes, "active=" + SceneManager.GetActiveScene().name, "players=" + PlayerAvatar.All.Count,
                    "me=" + (nm.LocalClient?.PlayerObject != null), "travel=" + (PlanetTravel.Current != null ? PlanetTravel.Current.Phase.ToString() : "-"));
                yield return new WaitForSeconds(0.5f);
            }
            Application.logMessageReceived -= OnLog;
            PlanetTravel.PhaseChanged -= OnTravel; // 기록을 닫은 뒤 종료 과정에서 불리지 않게
        }

        private static double Now => (DateTime.UtcNow - DateTime.UnixEpoch).TotalMilliseconds;
    }
}
