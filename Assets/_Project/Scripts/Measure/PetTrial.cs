using System.Collections;
using Game.Combat;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Measure
{
    /// <summary>
    /// 둘 다 자석펫이 있을 때 (정책 PET-01·05·07·08). 4m 떨어져 서서 호스트가 뭉치를 놓고 누가 주웠는지 남긴다.
    /// 게스트는 펫이 둘 다 보이는지와 자기 가방 숫자를 남긴다.
    /// </summary>
    public static class PetTrial
    {
        private const int Gold = 0;
        private const int Gem = 1;
        private const float Wait = 1.5f;

        public static IEnumerator Run(NetworkManager nm, MeasureLog log, PlayerAvatar me)
        {
            int byPet = 0;
            void Count(Pickup pickup, PlayerAvatar picker, int taken, bool pet) => byPet += pet ? 1 : 0;
            Pickup.Collected += Count;
            if (nm.IsServer) yield return Host(log, me);
            else
            {
                float until = Time.realtimeSinceStartup + 14f;
                while (nm.IsListening && nm.IsConnectedClient && Time.realtimeSinceStartup < until && byPet < 4) yield return null;
                yield return new WaitForSeconds(2.5f); // 먼저 나가면 호스트가 마지막 줄을 못 적는다
            }
            int pets = 0;
            foreach (PlayerAvatar a in PlayerAvatar.All) pets += a.MagnetPet.CatchPoint != null ? 1 : 0;
            log.Row("SEEN", "pets=" + pets + " byPet=" + byPet, Bag(me));
            log.Flush();
            Pickup.Collected -= Count;
            if (nm.IsServer) yield return new WaitForSeconds(3f); // 게스트가 다 적을 시간
        }

        private static IEnumerator Host(MeasureLog log, PlayerAvatar host)
        {
            PlayerAvatar guest = null;
            foreach (PlayerAvatar a in PlayerAvatar.All) if (a != host) guest = a;
            host.Location.ServerMoveTo(At(-2f), Quaternion.Euler(0f, 90f, 0f), PlayerPlace.OnPlanet); // 게스트를 본다 → 버리면 게스트 쪽
            guest.Location.ServerMoveTo(At(2f), Quaternion.identity, PlayerPlace.OnPlanet);
            foreach (PlayerAvatar a in PlayerAvatar.All) a.GetComponent<PlayerUnlocks>().ServerGrant(PlayerUnlock.MagnetPet);
            yield return new WaitForSeconds(Wait);
            log.Row("START", Bag(host), Bag(guest), "distance=" + Vector3.Distance(host.transform.position, guest.transform.position));

            PickupPool.Current.ServerSpawn(Gold, 5, At(1f));
            yield return new WaitForSeconds(Wait);
            log.Row("NEAR_GUEST", Bag(host), Bag(guest));

            PickupPool.Current.ServerSpawn(Gold, 7, At(-1f));
            yield return new WaitForSeconds(Wait);
            log.Row("NEAR_HOST", Bag(host), Bag(guest));

            host.Inventory.ServerAdd(Gem, 1000);
            PickupPool.Current.ServerSpawn(Gem, 5, At(-1f));
            yield return new WaitForSeconds(Wait);
            log.Row("HOST_FULL", Bag(host), Bag(guest));

            int dropped = host.GetComponent<PlayerDropper>().ServerDrop(Gold);
            yield return new WaitForSeconds(Wait);
            // 떨어지는 쪽은 그때 조준 방향이라 정해져 있지 않다 → 뭉치 옆으로 게스트를 보낸다 (둘 다 2m 안)
            Vector3 pile = Pickup.Active.Count > 0 ? Pickup.Active[0].transform.position : host.transform.position;
            log.Row("HOST_DROPS_" + dropped, Bag(host), Bag(guest), "left=" + Pickup.Active.Count
                + " fromHost=" + Vector3.Distance(pile, host.transform.position) + " fromGuest=" + Vector3.Distance(pile, guest.transform.position));
            guest.Location.ServerMoveTo(PlanetGround.PointAbove(new float2(pile.x, pile.z + 2f), 0f), Quaternion.identity, PlayerPlace.OnPlanet);
            yield return new WaitForSeconds(Wait);
            log.Row("GUEST_COMES", Bag(host), Bag(guest), "left=" + Pickup.Active.Count);
        }

        private static Vector3 At(float x) => PlanetGround.PointAbove(new float2(x, -6f), 0f);

        private static string Bag(PlayerAvatar who) => "gold=" + who.Inventory.CountSynced(Gold) + " gem=" + who.Inventory.CountSynced(Gem);
    }
}
