using System;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 구르기 (Space / 패드 A). 규칙은 <see cref="RollRules"/>(순수 C#).
    ///   소유자: 입력·쿨타임 예측·방향을 정하고 바로 구른다 (이동은 소유자 권한, 실제 이동은 <see cref="PlayerMovement"/>가 <see cref="TryTakeRollStep"/>으로 가져간다).
    ///          구르는 동안 사격(<see cref="IFireBlocker"/>)과 몬스터 몸 충돌을 끈다. 시작 시각(서버 시각)만 서버에 보낸다.
    ///   서버: 쿨타임·시각을 검증하고 받아 준 시작 시각으로 무적을 판정한다 (<see cref="ServerIsInvulnerable"/>, <see cref="PlayerHealth"/>가 묻는다).
    ///   모두: 구르기 시작 알림(<see cref="RollStarted"/>)으로 동작을 튼다. 남의 화면엔 서버가 알린다. 동기화 변수는 늘리지 않는다.
    /// 실행: 입력·이동 소유자, 무적·쿨타임 판정 서버, 연출 모두.
    /// </summary>
    [DefaultExecutionOrder(-50)] // 같은 프레임의 PlayerMovement·PlayerShooter보다 먼저 시작을 정한다
    [RequireComponent(typeof(PlayerAvatar), typeof(CharacterController))]
    public sealed class PlayerRoller : NetworkBehaviour, IFireBlocker
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private RollSettings _settings;
        [Tooltip("구르기 버튼 (Player/Roll, Space·패드 A)")]
        [SerializeField] private InputActionReference _rollAction;
        [Tooltip("이동 입력 (Player/Move). 구르는 방향")]
        [SerializeField] private InputActionReference _moveAction;
        [Tooltip("디버그: 무적 동안 몸을 밝게 칠한다 (모든 화면, 로컬). 렌더러를 끄면 Animator(CullUpdateTransforms)가 뼈 갱신을 멈춰 동작이 끊긴다 → 색만 바꾼다")]
        [SerializeField] private bool _debugTintInvulnerable; // 기본 꺼짐 (켜 두면 어색하다는 피드백, 2026-12-17)
        [Tooltip("무적 동안 몸 기본색 배율. 팔레트 재질은 텍스처 × 기본색이라 1보다 커야 밝아진다")]
        [SerializeField, ColorUsage(false, true)] private Color _debugInvulnerableColor = new Color(1.8f, 1.8f, 2.4f, 1f);

        private PlayerAvatar _avatar;
        private CharacterController _controller;
        private PlayerSkin _skin;
        private PlayerAim _aim;
        private IRollBlocker[] _blockers;
        private Transform _cameraTransform;
        private RollParams _params;

        // 소유자 (로컬 시각 = Time.timeAsDouble: 이동이 부드럽게)
        private double _localStart = RollRules.Never;
        private float _stepElapsed;
        private float2 _direction;
        private bool _passingThrough;
        private double _lastStamp = RollRules.Never; // 보낸 시작 시각 (서버 시각)

        // 서버
        private double _serverLastStart = RollRules.Never;

        // 모두: 연출 (로컬 시각)
        private double _shownStart = RollRules.Never;
        private SkinnedMeshRenderer[] _bodies = Array.Empty<SkinnedMeshRenderer>(); // 몸통만 (가방 표시등은 BackpackGearView가 따로 칠한다)
        private MaterialPropertyBlock _tintBlock;
        private bool _tinted;

        /// <summary>구르기 시작 (이 화면 기준). 동작·먼지를 튼다. 실행: 모두, 로컬.</summary>
        public event Action RollStarted;

        /// <summary>소유자: 지금 구르는 중.</summary>
        public bool IsRolling => RollRules.IsRolling(_localStart, Time.timeAsDouble, _params);

        /// <summary>소유자: 구르는 방향 (XZ). 구르는 중일 때만 의미 있음.</summary>
        public float2 Direction => _direction;

        /// <summary>구르는 시간 (초). 동작 재생 속도를 맞출 때.</summary>
        public float Duration => _params.Duration;

        public bool BlocksFire => IsRolling;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _controller = GetComponent<CharacterController>();
            _skin = GetComponent<PlayerSkin>();
            _aim = GetComponent<PlayerAim>();
            _blockers = GetComponents<IRollBlocker>();
            _params = _settings.Params;
            if (_skin != null) _skin.VisualChanged += HandleVisualChanged;
        }

        public override void OnDestroy()
        {
            if (_skin != null) _skin.VisualChanged -= HandleVisualChanged;
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _rollAction.action.Enable();
            _moveAction.action.Enable();
            _cameraTransform = Camera.main != null ? Camera.main.transform : null;
            if (_avatar.Movement != null) _avatar.Movement.Warped += HandleWarped;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && _avatar.Movement != null) _avatar.Movement.Warped -= HandleWarped;
            SetPassThrough(false);
            SetTinted(false);
        }

        private void Update()
        {
            if (IsSpawned && IsOwner) OwnerUpdate();
            UpdateDebugTint();
        }

        // 소유자: 입력 → 시작, 끝나면 충돌 복구
        private void OwnerUpdate()
        {
            double now = Time.timeAsDouble;
            if (_passingThrough && !RollRules.IsRolling(_localStart, now, _params)) SetPassThrough(false);

            if (_rollAction.action.WasPressedThisFrame()) TryStart(PickDirection());
        }

        /// <summary>테스트·봇용: 버튼과 같은 경로로 구르기 시작 (방향 직접 지정). 반환: 시작했나. 실행: 소유자.</summary>
        public bool DebugTryRoll(float2 direction) =>
            IsSpawned && IsOwner && TryStart(RollRules.PickDirection(direction, false, float2.zero, new float2(transform.forward.x, transform.forward.z)));

        // 소유자: 쿨타임·막는 행동 확인 후 시작
        private bool TryStart(float2 direction)
        {
            double now = Time.timeAsDouble;
            if (_avatar.Health != null && _avatar.Health.IsDead) return false;
            if (!RollRules.CanStart(_localStart, now, _params) || IsBlocked()) return false;

            _direction = direction;
            _localStart = now;
            _stepElapsed = 0f;
            SetPassThrough(true);

            _lastStamp = RollRules.StampStartTime(NetworkManager.ServerTime.Time, _lastStamp, _params, _settings.MaxStampRewind);
            RollRpc(_lastStamp);
            ShowStart();
            return true;
        }

        /// <summary>
        /// 이번 프레임 구르기 이동량 (m, XZ 방향 포함). 구르는 중이 아니면 false. 끝나는 프레임엔 남은 거리까지 준다.
        /// 실행: 소유자 (<see cref="PlayerMovement"/>가 프레임마다 한 번).
        /// </summary>
        public bool TryTakeRollStep(out float2 step)
        {
            step = float2.zero;
            if (double.IsNegativeInfinity(_localStart)) return false;
            float elapsed = (float)(Time.timeAsDouble - _localStart);
            if (_stepElapsed >= _params.Duration) return false;

            float to = math.min(elapsed, _params.Duration);
            step = _direction * RollRules.DistanceBetween(_stepElapsed, to, _params);
            _stepElapsed = to;
            return true;
        }

        private bool IsBlocked()
        {
            foreach (IRollBlocker blocker in _blockers)
                if (blocker.BlocksRoll) return true;
            return false;
        }

        // 이동 입력(카메라 기준) → 조준 → 지금 바라보는 쪽
        private float2 PickDirection()
        {
            Vector2 input = _moveAction.action.ReadValue<Vector2>();
            float cameraYaw = _cameraTransform != null ? _cameraTransform.eulerAngles.y : 0f;
            float3 move = QuarterViewMovement.ToWorldDirection(input, cameraYaw);
            float2 aim = float2.zero;
            bool hasAim = _aim != null && _avatar.Location.Place == PlayerPlace.OnPlanet && _aim.TryGetDirection(out aim);
            Vector3 forward = transform.forward;
            return RollRules.PickDirection(move.xz, hasAim, aim, new float2(forward.x, forward.z));
        }

        // 순간이동(사망·귀환·출격)하면 구르기를 끊는다
        private void HandleWarped(Vector3 delta)
        {
            _stepElapsed = _params.Duration;
            _localStart = math.min(_localStart, Time.timeAsDouble - _params.Duration);
            SetPassThrough(false);
        }

        // 소유자: 구르는 동안만 몬스터 몸을 통과한다 (벽·경계는 그대로 막힘)
        private void SetPassThrough(bool on)
        {
            if (_passingThrough == on || _controller == null) return;
            _passingThrough = on;
            _controller.excludeLayers = on ? _settings.PassThroughLayers : (LayerMask)0;
        }

        /// <summary>구르기 시작을 알림. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RollRpc(double startTime)
        {
            double now = NetworkManager.ServerTime.Time;
            bool dead = _avatar.Health != null && _avatar.Health.IsDead;
            RollRejectReason reason = RollRules.Validate(startTime, _serverLastStart, now, dead, _params,
                _settings.IntervalTolerance, _settings.MaxStartAge, out double accepted);
            if (reason == RollRejectReason.Dead) return;
            if (reason == RollRejectReason.None) _serverLastStart = accepted;
            else Debug.Log($"[PlayerRoller] client {OwnerClientId} 구르기 무적 거부: {reason} (나이 {now - startTime:F3}초)");

            // 이동은 이미 소유자가 했다 → 거부돼도 동작은 보여 준다 (무적만 없음)
            RollShownRpc();
        }

        /// <summary>남의 화면에 구르는 동작. 실행: 서버 → 소유자 외 모두.</summary>
        [Rpc(SendTo.NotOwner)]
        private void RollShownRpc() => ShowStart();

        /// <summary>그 서버 시각에 무적이었나 (서버가 받아 준 시작 시각 기준). 실행: 서버.</summary>
        public bool ServerIsInvulnerable(double serverTime) => RollRules.IsInvulnerable(_serverLastStart, serverTime, _params);

        /// <summary>
        /// 이 플레이어가 받을 피해를 판정까지 미룰 시간 (초). 게스트는 늦게 보고 늦게 알리므로 그만큼 기다려야 구르기가 통한다.
        /// 호스트 자신은 0. 실행: 서버.
        /// </summary>
        public float ServerDamageDelay()
        {
            bool ownerIsHost = OwnerClientId == NetworkManager.ServerClientId;
            float rtt = ownerIsHost ? 0f : NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(OwnerClientId) / 1000f;
            return RollRules.DamageDelay(ownerIsHost, rtt, _settings.DamageDelayBase, _settings.DamageDelayMax);
        }

        // 모두: 동작 + 디버그 깜빡임 시작
        private void ShowStart()
        {
            _shownStart = Time.timeAsDouble;
            RollStarted?.Invoke();
        }

        private void HandleVisualChanged(GameObject visual)
        {
            SetTinted(false);
            _bodies = visual != null ? visual.GetComponentsInChildren<SkinnedMeshRenderer>(true) : Array.Empty<SkinnedMeshRenderer>();
        }

        // 디버그: 무적 시간 동안 몸을 밝게 (이 화면 기준 시각, 판정은 서버)
        private void UpdateDebugTint() =>
            SetTinted(_debugTintInvulnerable && RollRules.IsInvulnerable(_shownStart, Time.timeAsDouble, _params));

        private void SetTinted(bool tinted)
        {
            if (_tinted == tinted) return;
            _tinted = tinted;
            if (tinted)
            {
                _tintBlock ??= new MaterialPropertyBlock();
                _tintBlock.SetColor(BaseColorId, _debugInvulnerableColor);
            }
            foreach (SkinnedMeshRenderer r in _bodies)
                if (r != null) r.SetPropertyBlock(tinted ? _tintBlock : null); // null = 원래 머티리얼 색
        }
    }
}
