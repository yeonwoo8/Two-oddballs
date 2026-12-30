using Game.Combat;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// E(Player/Interact)로 줍기: 소유자는 "주울게"만 보내고, 서버가 반경 안의 뭉치를 전부 판정해 인벤토리에 넣는다.
    /// 상한(<see cref="ItemData.CarryLimit"/>)을 넘는 만큼은 바닥에 남는다. 같은 뭉치를 둘이 동시에 눌러도 서버가 순서대로 처리해 한 번만 준다.
    /// 우주선에서는 엔진·상점도 E를 쓰므로 주울 뭉치가 있는 누름은 줍기가 먼저 가져간다 (<see cref="TookPressThisFrame"/>).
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
        private int _tookPressFrame = -1;

        /// <summary>이번 프레임의 E를 우주선 안 줍기에 썼나 (엔진·상점은 이 누름을 무시한다). 실행: 소유자.</summary>
        public bool TookPressThisFrame => _tookPressFrame == Time.frameCount;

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

        // 소유자 (서버가 다시 확인한다). 입력 콜백은 Update보다 먼저 온다 → 같은 누름을 엔진·상점이 보기 전에 표시된다
        private void HandlePickup(InputAction.CallbackContext _)
        {
            if (_avatar.Health.IsDead) return;
            if (_avatar.Location.Place == PlayerPlace.InShip)
            {
                if (PlayerEngineFeeder.LocalFocused || PlayerShopper.LocalOpen || !HasSomethingToPick()) return;
                _tookPressFrame = Time.frameCount;
            }
            RequestPickupRpc();
        }

        // 소유자: 반경 안에 가방에 들어갈 뭉치가 있나 (동기화된 값으로)
        private bool HasSomethingToPick()
        {
            float radiusSq = _settings.PickupRadius * _settings.PickupRadius;
            var pickups = Pickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup p = pickups[i];
                if (!InReach(p, radiusSq)) continue;
                int limit = _inventory.LimitOf(p.ItemId);
                if (limit == 0 || _inventory.CountSynced(p.ItemId) < limit) return true;
            }
            return false;
        }

        private bool InReach(Pickup p, float radiusSq)
        {
            if (p.Count <= 0 || !DropRules.CanPick(_avatar.Location.Place, p.Place, _avatar.Health.IsDead)) return false;
            Vector3 d = p.transform.position - transform.position;
            return d.x * d.x + d.z * d.z <= radiusSq;
        }

        /// <summary>반경 안 뭉치 전부 줍기. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestPickupRpc() => ServerPickupAround();

        /// <summary>반경 안 뭉치를 줍는다. 반환: 주운 뭉치 수. 실행: 서버.</summary>
        public int ServerPickupAround()
        {
            if (!IsServer) return 0;

            float radius = _settings.PickupRadius + _settings.ServerTolerance;
            float radiusSq = radius * radius;
            int picked = 0;

            // 뒤에서부터: 다 주운 뭉치는 디스폰되며 목록에서 빠진다
            var pickups = Pickup.Active;
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                if (i >= pickups.Count) continue;
                Pickup p = pickups[i];
                if (!InReach(p, radiusSq)) continue;

                int added = _inventory.ServerAdd(p.ItemId, p.Count);
                if (added <= 0) continue;
                p.ServerTake(added, _avatar);
                picked++;
            }
            return picked;
        }
    }
}
