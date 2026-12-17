using System.Collections.Generic;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// 우클릭(누르고 있기) 융합 조준.
    ///   소유자: 조준 중 느려짐(<see cref="IMoveSpeedModifier"/>), 내 조준선, 교차점 고리
    ///           (빈 고리 = 내 화면 계산, 채운 고리 = 서버 승인 <see cref="FusionCoordinator"/>),
    ///           조준 시작/끝(Reliable)과 방향(초당 15회, Unreliable, 2바이트)을 다른 컴퓨터에 보낸다.
    ///   다른 컴퓨터: 받은 방향으로 동료 조준선을 그린다. 서버는 이 입력으로 교차를 승인한다(판정은 Coordinator).
    /// 실행: 입력·고리 표시 소유자, 조준선 표시 모두.
    /// </summary>
    [RequireComponent(typeof(PlayerLocation), typeof(PlayerAim))]
    public sealed class PlayerFusionAim : NetworkBehaviour, IMoveSpeedModifier
    {
        private static readonly List<PlayerFusionAim> _all = new List<PlayerFusionAim>();

        [SerializeField] private FusionSettings _settings;
        [Tooltip("조준선 길이·높이에 쓴다 (사거리 = 탄속 × 수명)")]
        [SerializeField] private WeaponData _weapon;
        [Tooltip("융합 조준 버튼 (Player/FusionAim, 우클릭)")]
        [SerializeField] private InputActionReference _aimAction;
        [SerializeField] private LineRenderer _line;
        [Tooltip("교차점 고리: 빈 고리 = 내 화면 계산, 채운 고리 = 서버 승인")]
        [SerializeField] private FusionRingView _ring;
        [Tooltip("승인 순간 효과음 (없으면 소리 없이)")]
        [SerializeField] private AudioSource _approvedSound;

        private PlayerLocation _location;
        private PlayerRoller _roller;
        private PlayerAim _aim;
        private PlayerSkin _skin;
        private Color _lineColor = Color.clear;

        // 조준선은 땅을 따라 휘므로 여러 점으로 나눠 그린다 (할당 없이 재사용)
        private const int LinePoints = 17;
        private readonly Vector3[] _linePoints = new Vector3[LinePoints];

        // 소유자
        private bool _sentAiming;
        private float _nextSendTime;
        private bool _botControlled;
        private bool _botAiming;
        private float2 _botDirection;

        // 다른 컴퓨터가 받은 이 플레이어의 조준 (서버 판정에도 쓴다)
        private bool _remoteAiming;
        private float2 _remoteDirection;
        private float _remoteReceivedTime = float.NegativeInfinity;


        /// <summary>스폰된 모든 플레이어의 융합 조준 (동료 찾기용).</summary>
        public static IReadOnlyList<PlayerFusionAim> All => _all;

        /// <summary>이 컴퓨터가 아는 한 조준 중인가 (소유자: 입력, 다른 컴퓨터: 받은 상태가 최신일 때).</summary>
        public bool IsAiming { get; private set; }

        /// <summary>조준 방향 (XZ 단위 벡터).</summary>
        public float2 AimDirection { get; private set; }

        public PlayerLocation Location => _location;

        public FusionSettings Settings => _settings;

        public float SpeedMultiplier => IsOwner && IsAiming ? _settings.AimMoveMultiplier : 1f;

        private void Awake()
        {
            _location = GetComponent<PlayerLocation>();
            _roller = GetComponent<PlayerRoller>();
            _skin = GetComponent<PlayerSkin>();
            _aim = GetComponent<PlayerAim>();
            _line.useWorldSpace = true;
            _line.positionCount = LinePoints;
            _line.widthMultiplier = _settings.AimLineWidth;
            _line.enabled = false;
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            _all.Add(this);
            if (IsOwner) _aimAction.action.Enable();
            enabled = true; // 소유자: 입력, 다른 컴퓨터: 동료 조준선 표시
        }

        public override void OnNetworkDespawn()
        {
            _all.Remove(this);
            enabled = false;
            IsAiming = false;
            _line.enabled = false;
            _ring.Show(FusionRingState.Hidden, Vector3.zero);
        }

        private void Update()
        {
            if (IsOwner) OwnerUpdate();
            else RemoteUpdate();

            _line.enabled = IsAiming;
            if (!IsAiming) return;
            ApplyLineColor();
            DrawLine(_line, AimDirection);
        }

        /// <summary>
        /// 테스트 봇 전용: 입력(우클릭·커서) 대신 이 값으로 조준한다. 이후 전송·판정 경로는 사람이 조준할 때와 같다.
        /// 실행: 소유자 (<see cref="Game.Net.DebugFusionPartnerBot"/>, 에디터 전용).
        /// </summary>
        public void DebugSetBotAim(bool aiming, float2 direction)
        {
            _botControlled = true;
            _botAiming = aiming;
            if (aiming) _botDirection = math.normalizesafe(direction);
        }

        /// <summary>테스트 봇이 손을 뗀다: 다시 사람 입력으로. 실행: 소유자.</summary>
        public void DebugReleaseBot() => _botControlled = _botAiming = false;

        private void OwnerUpdate()
        {
            bool onPlanet = _location.Place == PlayerPlace.OnPlanet;
            bool aiming;
            if (_botControlled)
            {
                aiming = _botAiming && onPlanet;
                if (aiming) AimDirection = _botDirection;
            }
            else
            {
                aiming = _aimAction.action.IsPressed() && onPlanet && !(_roller != null && _roller.IsRolling); // 구르는 동안 조준 불가
                if (_aim.TryGetDirection(out float2 direction)) AimDirection = direction;
            }
            IsAiming = aiming;

            if (aiming != _sentAiming)
            {
                _sentAiming = aiming;
                AimStateRpc(aiming);
                _nextSendTime = 0f; // 시작하자마자 방향도 보낸다
            }
            if (aiming && Time.time >= _nextSendTime)
            {
                _nextSendTime = Time.time + _settings.AimSendInterval;
                AimDirectionRpc(AimAngleCodec.Encode(AimDirection));
            }

            UpdateCrossPreview();
        }

        private void RemoteUpdate()
        {
            IsAiming = _remoteAiming && Time.time - _remoteReceivedTime < _settings.AimStaleSeconds;
            AimDirection = _remoteDirection;
        }

        // 교차점 고리: 서버 승인이 있으면 채운 고리(확정), 없으면 내 화면 계산으로 빈 고리(예측).
        // "채운 고리가 보이면 반드시 융합"이 되도록 채움은 서버 값만 쓴다.
        private void UpdateCrossPreview()
        {
            FusionRingState state = FusionRingState.Hidden;
            float2 at = float2.zero;

            FusionCoordinator coordinator = FusionCoordinator.Current;
            if (IsAiming && coordinator != null && coordinator.TryGetApproval(out _, out float2 approved))
            {
                state = FusionRingState.Filled;
                at = approved;
            }
            else if (IsAiming && IsCharged() && TryGetAimLine(out AimLine mine))
            {
                foreach (PlayerFusionAim other in _all)
                {
                    if (other == this || !other.TryGetAimLine(out AimLine theirs)) continue;
                    if (FusionRules.TryCross(mine, theirs, _settings.MinCrossAngle, out at) != FusionRejectReason.None) continue;
                    state = FusionRingState.Empty;
                    break;
                }
            }

            if (state == FusionRingState.Filled && _ring.State != FusionRingState.Filled && _approvedSound != null) _approvedSound.Play();
            _ring.Show(state, PlanetGround.PointAboveUndug(at, _weapon.MuzzleHeight));
        }

        // 공명이 가득 차지 않으면 교차해도 융합이 안 되므로 빈 고리도 보이지 않는다
        private static bool IsCharged()
        {
            ResonanceMeter meter = ResonanceMeter.Current;
            return meter != null && meter.IsFull;
        }

        /// <summary>
        /// 소유자: 좌클릭에 실을 승인 번호 (조준 중이고 서버 승인이 있을 때). 없으면 0 → 일반 탄.
        /// 쏘는 쪽(<see cref="PlayerShooter"/>)은 새로 누른 클릭에만 이 값을 싣는다 (연사 중 승인이 들어와도 게이지를 날리지 않게).
        /// </summary>
        public uint ApprovalIdForFire()
        {
            FusionCoordinator coordinator = FusionCoordinator.Current;
            return IsAiming && coordinator != null && coordinator.TryGetApproval(out uint id, out _) ? id : 0u;
        }

        /// <summary>지금 조준선 (이 컴퓨터가 아는 값). 조준 중이 아니면 false.</summary>
        public bool TryGetAimLine(out AimLine line)
        {
            line = default;
            if (!IsAiming || math.lengthsq(AimDirection) < 1e-6f || _location.Place != PlayerPlace.OnPlanet) return false;
            Vector3 p = transform.position;
            line = new AimLine(new float2(p.x, p.z) + AimDirection * _weapon.MuzzleDistance, AimDirection, _weapon.Range);
            return true;
        }

        // 조준선 색 = 이 플레이어의 스킨 에너지 색 (Pip 분홍, Bloop 초록). 내 화면이든 동료 화면이든 같은 사람은 같은 색.
        // 스킨 번호는 스폰 직후 정해질 수 있어 그릴 때 확인한다 (바뀔 때만 적용).
        private void ApplyLineColor()
        {
            Color color = _skin != null ? _skin.EnergyColor : Color.white;
            if (color == _lineColor) return;
            _lineColor = color;
            _line.startColor = new Color(color.r, color.g, color.b, 0.9f);
            _line.endColor = new Color(color.r, color.g, color.b, 0f);
        }

        private void DrawLine(LineRenderer line, float2 direction)
        {
            Vector3 p = transform.position;
            float height = PlanetGround.HeightAbove(p) + _weapon.MuzzleHeight;
            float2 start = new float2(p.x, p.z) + direction * _weapon.MuzzleDistance;
            ShotPath path = PlanetGround.ShotFrom(start, height); // 탄과 같은 높이 계산
            for (int i = 0; i < LinePoints; i++)
                _linePoints[i] = PlanetGround.PointOn(path, start + direction * (_weapon.Range * i / (LinePoints - 1)));
            line.SetPositions(_linePoints);
        }

        // 조준 시작·끝: 놓쳤다가 선이 계속 남으면 안 되므로 Reliable
        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Owner)]
        private void AimStateRpc(bool aiming)
        {
            _remoteAiming = aiming;
            _remoteReceivedTime = Time.time;
        }

        // 조준 방향: 표시용, 최신 값만 의미 있으므로 Unreliable. 시작/끝은 바꾸지 않는다 (순서가 뒤바뀌어도 끝난 선이 살아나지 않게)
        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        private void AimDirectionRpc(ushort encodedAngle)
        {
            _remoteDirection = AimAngleCodec.Decode(encodedAngle);
            _remoteReceivedTime = Time.time;
        }
    }
}
