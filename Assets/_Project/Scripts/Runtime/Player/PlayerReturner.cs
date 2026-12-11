using Game.Ship;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 행성 위 우주선 앞(<see cref="ShipReturnPoint"/>)에서 E를 누르면 우주선 안으로 돌아간다.
    /// 소유자는 "들어갈게"만 보내고, 서버가 <see cref="ReturnRequestRules"/>로 다시 확인한 뒤
    /// 발밑 뭉치를 마저 줍고(줍기 요청과 순서가 바뀌어도 잃지 않게) → 우주선 빈 스폰 지점으로 옮기고 → 체력을 채운다.
    /// 들고 있던 보석·골드는 그대로 (엔진에 넣는 건 7번).
    /// 실행: 입력 소유자, 판정·이동 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar))]
    public sealed class PlayerReturner : NetworkBehaviour
    {
        [Tooltip("귀환 버튼 (Player/Interact, E — 줍기·채굴과 같은 키, 우주선 앞에서만 귀환)")]
        [SerializeField] private InputActionReference _returnAction;

        private PlayerAvatar _avatar;
        private PlayerLooter _looter;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _looter = GetComponent<PlayerLooter>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _returnAction.action.Enable();
            _returnAction.action.performed += HandleReturnPressed;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) _returnAction.action.performed -= HandleReturnPressed;
        }

        // 소유자: 우주선 앞에 있을 때만 요청 (서버가 다시 확인한다)
        private void HandleReturnPressed(InputAction.CallbackContext _)
        {
            if (_avatar.Location.Place != PlayerPlace.OnPlanet || _avatar.Health.IsDead) return;
            ShipReturnPoint point = ShipReturnPoint.Nearest(transform.position, out float distanceSq);
            if (point == null) return;
            float range = point.Settings.Range;
            if (distanceSq > range * range) return;
            RequestReturnRpc();
        }

        /// <summary>우주선으로 돌아가기. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestReturnRpc() => ServerTryReturn();

        /// <summary>검증 후 우주선 안으로. 반환: 들어갔나. 실행: 서버.</summary>
        public bool ServerTryReturn()
        {
            if (!IsServer) return false;

            ShipReturnPoint point = ShipReturnPoint.Nearest(transform.position, out _);
            ReturnRequestResult result = ReturnRequestRules.Validate(
                _avatar.Location.Place, _avatar.Health.IsDead, point != null,
                transform.position, point != null ? point.transform.position : Vector3.zero,
                point != null ? point.Settings.ServerRange : 0f);
            if (result != ReturnRequestResult.Ok)
            {
                Debug.Log($"[PlayerReturner] client {OwnerClientId} 귀환 거부: {result}");
                return false;
            }

            var shipPoint = _avatar.Health.ServerPickShipPoint();
            if (shipPoint == null)
            {
                Debug.LogError("[PlayerReturner] 우주선 씬에 SpawnPoint가 없음");
                return false;
            }

            if (_looter != null) _looter.ServerPickupAround(); // 같은 E로 보낸 줍기보다 먼저 처리돼도 발밑 뭉치를 잃지 않게
            _avatar.Location.ServerMoveTo(shipPoint.transform.position, shipPoint.transform.rotation, PlayerPlace.InShip);
            _avatar.Health.ServerRestoreFull();
            Debug.Log($"[PlayerReturner] client {OwnerClientId} 귀환 → {shipPoint.name}");
            return true;
        }
    }
}
