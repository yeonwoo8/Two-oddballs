using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 주 행동(왼쪽 클릭): 우주선 안에서는 커서 아래 물건과 상호작용 요청, 행성에서는 사격(구슬 작업에서 연결).
    /// 클라는 "이 물건을 쓰겠다"만 보내고, 거리·상태 검증은 서버의 <see cref="IInteractable"/> 구현이 한다.
    /// 실행: 클릭·레이캐스트는 소유자, 요청 처리는 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar), typeof(PlayerLocation))]
    public sealed class PlayerInteractor : NetworkBehaviour
    {
        private const int MaxHits = 8;

        [SerializeField] private InteractionSettings _settings;
        [Tooltip("주 행동 버튼 (Player/Attack, 왼쪽 클릭)")]
        [SerializeField] private InputActionReference _primaryAction;
        [Tooltip("커서 위치 (Player/Point)")]
        [SerializeField] private InputActionReference _pointAction;

        private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];
        private PlayerAvatar _avatar;
        private PlayerLocation _location;
        private Camera _camera;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _location = GetComponent<PlayerLocation>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _camera = Camera.main;
            _pointAction.action.Enable();
            _primaryAction.action.Enable();
            _primaryAction.action.performed += HandlePrimary;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) _primaryAction.action.performed -= HandlePrimary;
        }

        // 소유자
        private void HandlePrimary(InputAction.CallbackContext _)
        {
            if (_location.Place != PlayerPlace.InShip) return; // 행성에서는 사격 (구슬 작업)
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return; // HUD 클릭

            if (TryFindInteractable(_pointAction.action.ReadValue<Vector2>(), out NetworkObject target))
                RequestInteractRpc(target);
        }

        /// <summary>화면 좌표 아래에서 가장 가까운 상호작용 대상을 찾는다. 실행: 소유자.</summary>
        public bool TryFindInteractable(Vector2 screenPoint, out NetworkObject target)
        {
            target = null;
            if (_camera == null) return false;

            Ray ray = _camera.ScreenPointToRay(screenPoint);
            int count = Physics.RaycastNonAlloc(ray, _hits, _settings.RayLength, _settings.InteractableMask,
                QueryTriggerInteraction.Collide);

            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].distance >= nearest) continue;
                NetworkObject candidate = _hits[i].collider.GetComponentInParent<NetworkObject>();
                if (candidate == null || !candidate.TryGetComponent(out IInteractable _)) continue;
                nearest = _hits[i].distance;
                target = candidate;
            }
            return target != null;
        }

        /// <summary>서버에 상호작용 요청. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void RequestInteractRpc(NetworkObjectReference target)
        {
            if (!target.TryGet(out NetworkObject networkObject)) return;
            if (networkObject.TryGetComponent(out IInteractable interactable))
                interactable.ServerInteract(_avatar);
        }
    }
}
