using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Game.Net;
using Game.Player;
using Game.Ship;
using Game.UI;
using Unity.Netcode;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 재접속 복구를 실제 세션(Relay)으로 확인한다. 게스트가 세 번 돌아오고, 호스트는 들어올 때마다 게스트 상태를 남긴다.
    ///   1 처음 들어옴 → 호스트가 상태를 바꿔 둠 → 나갔다가 옴
    ///   2 되돌려졌나 → 게스트 프로세스를 강제 종료, run.py가 바로 다시 띄움 (again)
    ///   3 되돌려졌나 → 호스트가 게스트를 죽임 → 부활 대기 중에 나갔다가 옴
    ///   4 부활한 상태인가
    /// </summary>
    public static class RejoinTrial
    {
        private const float HostLimit = 90f;
        private const float GuestLimit = 40f;

        public static IEnumerator Run(NetworkManager nm, MeasureLog log, bool host, bool again, string codeFile)
        {
            void OnLog(string text, string stack, LogType type)
            {
                if (type != LogType.Log || text.StartsWith("[PlayerSpawner]")) log.Row(type.ToString(), text.Replace(',', ' ').Replace('\n', ' '));
            }
            Application.logMessageReceived += OnLog;
            SessionService session = Object.FindFirstObjectByType<SessionMenuPresenter>().Service;
            yield return host ? Host(nm, log, session, codeFile) : Guest(nm, log, session, again, codeFile);
            Application.logMessageReceived -= OnLog;
        }

        private static IEnumerator Host(NetworkManager nm, MeasureLog log, SessionService session, string codeFile)
        {
            _ = session.CreateAsync();
            float limit = Time.realtimeSinceStartup + HostLimit;
            while ((session.Code == null || ShipShop.Current == null || nm.LocalClient?.PlayerObject == null) && Time.realtimeSinceStartup < limit) yield return null;
            File.WriteAllText(codeFile, session.Code ?? "");

            ulong last = NetworkManager.ServerClientId;
            for (int visit = 1; visit <= 4; visit++)
            {
                PlayerAvatar guest = null;
                while (guest == null)
                {
                    if (Time.realtimeSinceStartup > limit) { log.Row("FAIL", "visit " + visit + " never came"); yield break; }
                    foreach (PlayerAvatar a in PlayerAvatar.All)
                        if (a.OwnerClientId != NetworkManager.ServerClientId && a.OwnerClientId != last) guest = a;
                    yield return null;
                }
                last = guest.OwnerClientId;
                log.Row("VISIT", visit, State(guest));
                log.Flush();
                if (visit == 1)
                {
                    guest.GetComponent<PlayerHealth>().ServerRestore(35);
                    var bag = guest.GetComponent<PlayerInventory>();
                    for (int i = 0; i < bag.Catalog.Count; i++) bag.ServerAdd(i, 10 + i);
                    guest.GetComponent<PlayerUnlocks>().ServerGrant(PlayerUnlock.MagnetPet);
                    ShopProduct product = ShipShop.Current.Data.Get(0);
                    for (int i = 0; i < product.Stock; i++) guest.GetComponent<PlayerShopStock>().ServerTake(0, product);
                    log.Row("CHANGED", State(guest));
                }
                if (visit == 3)
                {
                    yield return new WaitForSeconds(2f);
                    guest.Location.ServerMoveTo(guest.transform.position, Quaternion.identity, PlayerPlace.OnPlanet);
                    typeof(PlayerHealth).GetMethod("ServerResolve", BindingFlags.NonPublic | BindingFlags.Instance)
                        .Invoke(guest.GetComponent<PlayerHealth>(), new object[] { nm.ServerTime.Time, 9999 });
                    log.Row("KILLED", State(guest));
                }
            }
            yield return new WaitForSeconds(4f);
            yield return Wait(session.LeaveAsync());
        }

        private static IEnumerator Guest(NetworkManager nm, MeasureLog log, SessionService session, bool again, string codeFile)
        {
            float limit = Time.realtimeSinceStartup + GuestLimit;
            while (!File.Exists(codeFile) && Time.realtimeSinceStartup < limit) yield return null;
            string code = File.ReadAllText(codeFile);

            yield return Join(nm, log, session, code);
            if (again)
                while (Me(nm) != null && !Me(nm).GetComponent<PlayerHealth>().IsDead) yield return null;
            yield return new WaitForSeconds(again ? 1f : 2f);
            yield return Wait(session.LeaveAsync());
            yield return new WaitForSeconds(1f);
            yield return Join(nm, log, session, code);
            yield return new WaitForSeconds(2f);
            if (again) yield break;
            log.Dispose();
            Process.GetCurrentProcess().Kill(); // 튕김 흉내: 나간다는 말 없이 사라진다
        }

        // 한 번에 안 되면 (예전 자리가 아직 남아 있음) 이유를 남기고 다시
        private static IEnumerator Join(NetworkManager nm, MeasureLog log, SessionService session, string code)
        {
            float start = Time.realtimeSinceStartup;
            while (session.Phase != SessionPhase.InSession && Time.realtimeSinceStartup < start + GuestLimit)
            {
                yield return Wait(session.JoinAsync(code));
                if (session.Phase == SessionPhase.InSession) break;
                log.Row("JOINFAIL", (session.LastError ?? "").Replace(',', ' '));
                log.Flush();
                yield return new WaitForSeconds(2f);
            }
            while (Me(nm) == null && Time.realtimeSinceStartup < start + GuestLimit) yield return null;
            log.Row("JOINED", Time.realtimeSinceStartup - start, Me(nm) != null ? State(Me(nm)) : "no player");
            log.Flush();
        }

        private static PlayerAvatar Me(NetworkManager nm) =>
            nm.LocalClient?.PlayerObject != null ? nm.LocalClient.PlayerObject.GetComponent<PlayerAvatar>() : null;

        private static IEnumerator Wait(System.Threading.Tasks.Task task)
        {
            while (!task.IsCompleted) yield return null;
        }

        private static string State(PlayerAvatar who)
        {
            var health = who.GetComponent<PlayerHealth>();
            var bag = who.GetComponent<PlayerInventory>();
            string items = "";
            for (int i = 0; i < bag.Catalog.Count; i++) items += bag.CountSynced(i) + " ";
            string stock = "-";
            if (ShipShop.Current != null)
            {
                ShopProduct product = ShipShop.Current.Data.Get(0);
                var s = who.GetComponent<PlayerShopStock>();
                stock = s.Left(0, product) + " (" + s.SecondsLeft(0, product) + "s)";
            }
            return "client=" + who.OwnerClientId + " hp=" + health.Current + " dead=" + health.IsDead + " items=" + items
                + "unlocks=" + who.GetComponent<PlayerUnlocks>().Owned + " stock=" + stock;
        }
    }
}
