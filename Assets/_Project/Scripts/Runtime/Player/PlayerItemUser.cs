using System;
using Game.Combat;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 회복 캡슐 쓰기 (Q). 소유자는 "쓸게"만 보내고, 서버가 개수·체력을 확인해 회복하고 하나를 뺀다.
    /// 체력이 가득하거나 죽었으면 쓰이지 않는다 (낭비 방지). 회복량은 <see cref="ItemData.HealAmount"/>.
    /// 실행: 입력 소유자, 판정 서버, <see cref="Healed"/> 알림 모두.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar))]
    public sealed class PlayerItemUser : NetworkBehaviour
    {
        [SerializeField] private ItemData _healItem;
        [Tooltip("회복 버튼 (Player/UseItem, Q)")]
        [SerializeField] private InputActionReference _useAction;

        private PlayerAvatar _avatar;

        /// <summary>회복함 (회복한 양). 연출용. 실행: 모두, 로컬.</summary>
        public event Action<int> Healed;

        private void Awake() => _avatar = GetComponent<PlayerAvatar>();

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _useAction.action.Enable();
            _useAction.action.performed += HandleUse;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) _useAction.action.performed -= HandleUse;
        }

        // 소유자: 쓸 수 없는 게 뻔하면 보내지 않는다 (서버가 다시 확인한다)
        private void HandleUse(InputAction.CallbackContext _)
        {
            PlayerHealth health = _avatar.Health;
            if (health.IsDead || health.Current >= health.Max) return;
            if (_avatar.Inventory.CountSynced(_avatar.Inventory.Catalog.IdOf(_healItem)) <= 0) return;
            UseHealRpc();
        }

        /// <summary>캡슐 하나 쓰기 요청. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseHealRpc() => ServerUseHeal();

        /// <summary>캡슐 하나를 쓴다. 반환: 회복한 양 (못 썼으면 0, 캡슐도 줄지 않음). 실행: 서버.</summary>
        public int ServerUseHeal()
        {
            if (!IsServer) return 0;
            PlayerInventory inventory = _avatar.Inventory;
            int id = inventory.Catalog.IdOf(_healItem);
            if (inventory.ServerCount(id) <= 0) return 0;
            int healed = _avatar.Health.ServerHeal(_healItem.HealAmount);
            if (healed <= 0) return 0;
            inventory.ServerRemove(id, 1);
            HealedRpc(healed);
            return healed;
        }

        [Rpc(SendTo.Everyone)]
        private void HealedRpc(int amount) => Healed?.Invoke(amount);
    }
}
