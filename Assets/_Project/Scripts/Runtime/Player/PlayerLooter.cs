using Game.Combat;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// E(Player/Interact)로 줍기: 소유자는 "주울게"만 보내고, 서버가 반경 안의 뭉치를 전부 판정해 인벤토리에 넣는다.
    /// 상한(<see cref="ItemData.CarryLimit"/>)을 넘는 만큼은 바닥에 남는다. 같은 뭉치를 둘이 동시에 눌러도 서버가 순서대로 처리해 한 번만 준다.
    /// 실행: 입력 소유자, 판정 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar), typeof(PlayerInventory))]
    public sealed class PlayerLooter : NetworkBehaviour
    {
        [SerializeField] private LootSettings _settings;
        [Tooltip("줍기 버튼 (Player/Interact, E)")]
        [SerializeField] private InputActionReference _pickupAction;

        private PlayerAvatar _avatar;
        private PlayerInventory _inventory;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _inventory = GetComponent<PlayerInventory>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _pickupAction.action.Enable();
            _pickupAction.action.performed += HandlePickup;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) _pickupAction.action.performed -= HandlePickup;
        }

        // 소유자: 행성 위에 살아 있을 때만 요청 (서버가 다시 확인한다)
        private void HandlePickup(InputAction.CallbackContext _)
        {
            if (_avatar.Location.Place != PlayerPlace.OnPlanet || _avatar.Health.IsDead) return;
            RequestPickupRpc();
        }

        /// <summary>반경 안 뭉치 전부 줍기. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestPickupRpc() => ServerPickupAround();

        /// <summary>반경 안 뭉치를 줍는다. 반환: 주운 뭉치 수. 실행: 서버.</summary>
        public int ServerPickupAround()
        {
            if (!IsServer || _avatar.Location.Place != PlayerPlace.OnPlanet || _avatar.Health.IsDead) return 0;

            float radius = _settings.PickupRadius + _settings.ServerTolerance;
            float radiusSq = radius * radius;
            Vector3 me = transform.position;
            int picked = 0;

            // 뒤에서부터: 다 주운 뭉치는 디스폰되며 목록에서 빠진다
            var pickups = Pickup.Active;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                if (i >= pickups.Count) continue;
                Pickup p = pickups[i];
                Vector3 d = p.transform.position - me;
                if (d.x * d.x + d.z * d.z > radiusSq || p.Count <= 0) continue;

                int added = _inventory.ServerAdd(p.ItemId, p.Count);
                if (added <= 0) continue;
                p.ServerTake(added, _avatar);
                picked++;
            }
            return picked;
        }
    }
}
