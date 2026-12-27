using Game.Combat;
using Game.Level;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Player
{
    /// <summary>
    /// 가방의 아이템을 앞쪽 바닥에 떨어뜨린다 (홀로그램에서 클릭). 동료에게 주거나 버릴 때. 줍기는 다른 뭉치와 같다(<see cref="PlayerLooter"/>).
    /// 소유자는 아이템 번호만 보낸다. 개수·방향·자리는 서버가 정한다.
    /// 가방에서 먼저 빼고 바닥에 만든다 → 연타해도 복사되지 않는다. 가까이에 같은 뭉치가 있으면 합쳐 네트워크 오브젝트가 쌓이지 않게 한다.
    /// 실행: 요청 소유자, 판정·생성 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar))]
    public sealed class PlayerDropper : NetworkBehaviour, IFireBlocker
    {
        private const float NavSampleRadius = 1.5f;

        [SerializeField] private LootSettings _settings;

        private PlayerAvatar _avatar;

        private void Awake() => _avatar = GetComponent<PlayerAvatar>();

        /// <summary>지금 떨어뜨릴 수 있나 (HUD 안내용). 실행: 모두.</summary>
        public bool CanDrop => DropRules.CanDrop(_avatar.Location.Place, _avatar.Health.IsDead);

        /// <summary>떨어뜨리려고 마우스를 누른 채 패널이 닫혀도 뗄 때까지 쏘지 않는다. HUD가 정한다. 실행: 소유자.</summary>
        public bool BlocksFire { get; set; }

        /// <summary>한 묶음을 떨어뜨리겠다고 요청. 실행: 소유자.</summary>
        public void RequestDrop(int itemId)
        {
            if (!IsOwner || !CanDrop || _avatar.Inventory.CountSynced(itemId) <= 0) return;
            DropRpc(itemId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void DropRpc(int itemId) => ServerDrop(itemId);

        /// <summary>한 묶음을 떨어뜨린다. 반환: 떨어뜨린 개수. 실행: 서버.</summary>
        public int ServerDrop(int itemId)
        {
            PickupPool pool = PickupPool.Current;
            if (!IsServer || pool == null || !CanDrop) return 0;

            PlayerInventory inventory = _avatar.Inventory;
            ItemData item = inventory.Catalog.Get(itemId);
            if (item == null) return 0;
            int amount = DropRules.Amount(inventory.ServerCount(itemId), item.DropAmount);
            if (amount <= 0 || !inventory.ServerRemove(itemId, amount)) return 0;

            Vector3 position = FindSpot();
            Pickup near = FindPile(itemId, position);
            if (near != null) near.ServerAdd(amount);
            else near = pool.ServerSpawn(itemId, amount, position);
            near.ServerMarkDroppedBy(_avatar); // 내 자석펫이 바로 되줍지 않게
            return amount;
        }

        // 앞쪽 바닥. 벽 너머로 넘어가지 않게 NavMesh를 따라가다 막히면 그 앞에 놓는다
        private Vector3 FindSpot()
        {
            Vector3 from = transform.position;
            Vector3 spot = from + transform.forward * _settings.DropDistance;
            if (NavMesh.SamplePosition(from, out NavMeshHit start, NavSampleRadius, NavMesh.AllAreas)
                && NavMesh.Raycast(start.position, spot, out NavMeshHit wall, NavMesh.AllAreas))
                spot = wall.position;
            return PlanetGround.PointAbove(new float2(spot.x, spot.z), 0f); // NavMesh 높이는 근삿값이라 땅 공식으로
        }

        private Pickup FindPile(int itemId, Vector3 position)
        {
            float radiusSq = _settings.MergeRadius * _settings.MergeRadius;
            var pickups = Pickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup p = pickups[i];
                if (p.ItemId != itemId || p.Count <= 0) continue;
                Vector3 d = p.transform.position - position;
                if (d.x * d.x + d.z * d.z <= radiusSq) return p;
            }
            return null;
        }
    }
}
