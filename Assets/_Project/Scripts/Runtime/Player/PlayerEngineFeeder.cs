using System;
using Game.Ship;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 우주선 엔진에 보석 넣기. 엔진 앞에서 E → 내 화면만 엔진으로 줌(<see cref="LocalFocusChanged"/>), 그 자리에 멈춤.
    /// 줌 상태에서 E를 다시 눌러 누르고 있는 동안 서버(<see cref="ShipEngine"/>)가 초당 개수만큼 넣는다. 이동 키·Esc로 줌을 푼다.
    /// 게이지가 가득이면 같은 E를 새로 눌러 <see cref="EngineSettings.LaunchHoldSeconds"/>만큼 누르고 있어 다음 행성으로 출발한다
    /// (넣던 E를 계속 누르고 있다가 바로 출발하지 않게 새로 누른 것만 센다).
    /// 소유자는 "넣기 시작/멈춤", "출발"만 보내고 검증·개수는 서버가 정한다 (광맥 채굴과 같은 구조).
    /// 실행: 입력·줌·이동/사격 막기 소유자, 판정 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar))]
    public sealed class PlayerEngineFeeder : NetworkBehaviour, IMoveSpeedModifier, IFireBlocker, IRollBlocker
    {
        private const float MoveCancelThreshold = 0.2f;

        [Tooltip("엔진 보기·넣기 버튼 (Player/Interact, E)")]
        [SerializeField] private InputActionReference _interactAction;
        [Tooltip("이동 입력 (Player/Move). 누르면 줌을 푼다")]
        [SerializeField] private InputActionReference _moveAction;
        [Tooltip("줌 풀기 (UI/Cancel, Esc)")]
        [SerializeField] private InputActionReference _cancelAction;

        private PlayerLooter _looter;
        private bool _focused;   // 소유자: 엔진을 보고 있나
        private bool _feeding;   // 소유자: 넣는 중으로 보나 (요청을 보낸 순간부터)
        private float _launchHeld = -1f; // 소유자: 출발 버튼을 누르고 있은 시간 (안 누름 = 음수)

        /// <summary>내 캐릭터가 엔진 줌에 들어가거나 나옴. 카메라·HUD가 구독. 실행: 소유자, 로컬.</summary>
        public static event Action<bool> LocalFocusChanged;

        /// <summary>내 캐릭터가 지금 엔진을 보고 있나.</summary>
        public static bool LocalFocused { get; private set; }

        public PlayerAvatar Avatar { get; private set; }

        /// <summary>소유자: 넣는 중 (HUD).</summary>
        public bool IsFeeding => _feeding;

        /// <summary>소유자: 출발 누르기 진행 (0~1, HUD).</summary>
        public float LaunchHoldProgress
        {
            get
            {
                ShipEngine engine = ShipEngine.Current;
                return engine == null || _launchHeld < 0f ? 0f : Mathf.Clamp01(_launchHeld / Mathf.Max(0.01f, engine.Settings.LaunchHoldSeconds));
            }
        }

        public float SpeedMultiplier => _focused ? 0f : 1f;
        public bool BlocksFire => _focused;
        public bool BlocksRoll => _focused; // 엔진 앞 줌 중에는 Space로 구르지 않는다

        private void Awake()
        {
            Avatar = GetComponent<PlayerAvatar>();
            _looter = GetComponent<PlayerLooter>();
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _interactAction.action.Enable();
            _moveAction.action.Enable();
            _cancelAction.action.Enable();
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) SetFocus(false);
            enabled = false;
            if (IsServer && ShipEngine.Current != null) ShipEngine.Current.ServerStopFeed(this);
        }

        // 소유자
        private void Update()
        {
            ShipEngine engine = ShipEngine.Current;
            bool inShip = Avatar.Location.Place == PlayerPlace.InShip && !Avatar.Health.IsDead;
            bool traveling = PlanetTravel.Current != null && PlanetTravel.Current.IsDoorLocked; // 이동 중엔 줌을 풀어 카운트다운을 보게
            bool inRange = engine != null && inShip && !traveling && engine.DistanceSqXZ(transform.position) <= engine.Settings.Range * engine.Settings.Range;

            if (!_focused)
            {
                if (inRange && _interactAction.action.WasPressedThisFrame() && !_looter.TookPressThisFrame) SetFocus(true);
                return; // 줌에 들어간 그 누름으로는 넣지 않는다 (다시 눌러야 넣기 시작)
            }

            bool moving = _moveAction.action.ReadValue<Vector2>().sqrMagnitude > MoveCancelThreshold * MoveCancelThreshold;
            if (!inRange || moving || _cancelAction.action.WasPressedThisFrame())
            {
                SetFocus(false);
                return;
            }

            if (engine.IsCurrentFull && !_feeding)
            {
                UpdateLaunchHold(engine);
                return;
            }
            _launchHeld = -1f;

            if (!_feeding && _interactAction.action.WasPressedThisFrame())
            {
                _feeding = true;
                StartFeedRpc();
            }
            else if (_feeding && !_interactAction.action.IsPressed())
            {
                _feeding = false;
                StopFeedRpc();
            }
        }

        // 소유자: 가득 찬 엔진에서 E를 새로 눌러 끝까지 누르고 있으면 출발 요청 한 번
        private void UpdateLaunchHold(ShipEngine engine)
        {
            if (_interactAction.action.WasPressedThisFrame()) _launchHeld = 0f;
            else if (!_interactAction.action.IsPressed()) _launchHeld = -1f;
            if (_launchHeld < 0f) return;

            _launchHeld += Time.deltaTime;
            if (_launchHeld < engine.Settings.LaunchHoldSeconds) return;
            _launchHeld = -1f; // 거부돼도 다시 눌러야 한다
            RequestLaunchRpc();
        }

        private void SetFocus(bool focused)
        {
            _launchHeld = -1f;
            if (!focused && _feeding)
            {
                _feeding = false;
                StopFeedRpc();
            }
            if (_focused == focused) return;
            _focused = focused;
            LocalFocused = focused;
            LocalFocusChanged?.Invoke(focused);
        }

        /// <summary>넣기 시작. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void StartFeedRpc()
        {
            ShipEngine engine = ShipEngine.Current;
            if (engine == null || !engine.ServerTryStartFeed(this)) FeedEndedRpc(); // 거부: 소유자 상태를 되돌린다
        }

        /// <summary>넣기 멈춤. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void StopFeedRpc()
        {
            if (ShipEngine.Current != null) ShipEngine.Current.ServerStopFeed(this);
        }

        /// <summary>다음 행성으로 출발. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestLaunchRpc()
        {
            if (PlanetTravel.Current != null) PlanetTravel.Current.ServerTryLaunch(Avatar);
        }

        /// <summary>서버가 끊음 (가득·보석 없음·자리 뜸). 실행: 서버.</summary>
        public void ServerFeedEnded() => FeedEndedRpc();

        // 소유자: 줌은 그대로, 넣기만 멈춤 (E를 새로 눌러야 다시 시작)
        [Rpc(SendTo.Owner)]
        private void FeedEndedRpc() => _feeding = false;
    }
}
