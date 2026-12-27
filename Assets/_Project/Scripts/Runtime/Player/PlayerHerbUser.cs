using Game.Combat;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 회복초 쓰기 (E 한 번). 소유자는 "이걸 쓸게"만 보내고, 서버의 <see cref="HealHerb.ServerUse"/>가 판정한다.
    /// E는 줍기·채굴·귀환과 같은 키라 회복초는 광맥과 우주선 앞에서 떨어뜨려 놓는다 (씬 테스트가 확인).
    /// 실행: 입력 소유자, 판정 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar))]
    public sealed class PlayerHerbUser : NetworkBehaviour
    {
        [Tooltip("쓰기 버튼 (Player/Interact, E)")]
        [SerializeField] private InputActionReference _useAction;

        private PlayerAvatar _avatar;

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

        // 소유자: 쓸 수 있는 것 중 가장 가까운 하나만
        private void HandleUse(InputAction.CallbackContext _)
        {
            HealHerb nearest = null;
            float nearestSq = float.MaxValue;
            foreach (HealHerb herb in HealHerb.Active)
            {
                float sq = herb.DistanceSqXZ(transform.position);
                if (sq >= nearestSq || !herb.CanUse(_avatar)) continue;
                nearestSq = sq;
                nearest = herb;
            }
            if (nearest != null) UseHerbRpc(nearest.NetworkObject);
        }

        /// <summary>회복초 쓰기 요청. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseHerbRpc(NetworkObjectReference target)
        {
            if (target.TryGet(out NetworkObject obj) && obj.TryGetComponent(out HealHerb herb)) herb.ServerUse(_avatar);
        }
    }
}
