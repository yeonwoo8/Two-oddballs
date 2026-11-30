using System.Collections.Generic;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// 우클릭(누르고 있기) 융합 조준.
    ///   소유자: 조준 중 느려짐(<see cref="IMoveSpeedModifier"/>), 내 조준선, 동료 조준선과의 교차 미리보기,
    ///           조준 시작/끝(Reliable)과 방향(초당 15회, Unreliable, 2바이트)을 다른 컴퓨터에 보낸다.
    ///   다른 컴퓨터: 받은 방향으로 동료 조준선을 그린다. 표시용이며 판정 근거가 아니다.
    ///   서버: 쏜 사람의 발사 요청 + 서버가 받은 동료의 최신 조준선으로 교차 판정(<see cref="FusionRules"/>),
    ///         성공하면 교차점에 합체 구체(<see cref="FusionOrb"/>)를 띄운다.
    /// 실행: 입력·미리보기 소유자, 표시 모두, 판정 서버.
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
        [Tooltip("두 조준선이 만나는 자리 표시 (소유자 화면)")]
        [SerializeField] private Transform _crossMarker;
        [SerializeField] private FusionOrb _orbPrefab;

        private PlayerLocation _location;
        private PlayerAim _aim;
        private PlayerSkin _skin;
        private Color _lineColor = Color.clear;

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
            _skin = GetComponent<PlayerSkin>();
            _aim = GetComponent<PlayerAim>();
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.widthMultiplier = _settings.AimLineWidth;
            _line.enabled = false;
            _crossMarker.gameObject.SetActive(false);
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
            _crossMarker.gameObject.SetActive(false);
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
                aiming = _aimAction.action.IsPressed() && onPlanet;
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

        // 내 조준선과 동료 조준선이 만나면 그 자리를 보여 준다 (서버와 같은 계산)
        private void UpdateCrossPreview()
        {
            bool show = false;
            ResonanceMeter meter = ResonanceMeter.Current;
            bool charged = meter != null && meter.IsFull; // 게이지가 없으면 교차해도 융합이 안 되므로 표시하지 않는다
            if (charged && IsAiming && TryGetAimLine(out AimLine mine))
            {
                foreach (PlayerFusionAim other in _all)
                {
                    if (other == this || !other.TryGetAimLine(out AimLine theirs)) continue;
                    if (FusionRules.TryCross(mine, theirs, _settings.MinCrossAngle, out float2 point) != FusionRejectReason.None) continue;
                    _crossMarker.position = new Vector3(point.x, transform.position.y + _weapon.MuzzleHeight, point.y);
                    show = true;
                    break;
                }
            }
            if (_crossMarker.gameObject.activeSelf != show) _crossMarker.gameObject.SetActive(show);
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

        /// <summary>
        /// 서버: 이 플레이어가 조준 중에 쏜 탄으로 융합을 시도한다. 쏜 사람의 선은 발사 요청 값,
        /// 동료의 선은 서버가 받은 최신 조준선. 성공하면 합체 구체를 띄우고 true (그 탄은 일반 탄으로 나가지 않는다).
        /// 공명 게이지가 가득 차 있어야 하고(성공하면 전부 쓴다), 구체는 한 번에 하나.
        /// </summary>
        public bool ServerTryFuse(float2 origin, float2 direction)
        {
            if (!IsServer || !IsAiming || FusionOrb.Active.Count > 0) return false;
            ResonanceMeter meter = ResonanceMeter.Current;
            if (meter == null || !meter.IsFull)
            {
                Debug.Log($"[Fusion] client {OwnerClientId} 융합 불가: 공명 게이지 부족 → 일반 탄");
                return false;
            }

            var mine = new AimLine(origin, direction, _weapon.Range);
            FusionRejectReason last = FusionRejectReason.PartnerNotAiming;
            foreach (PlayerFusionAim partner in _all)
            {
                if (partner == this || !partner.TryGetAimLine(out AimLine theirs)) continue;
                last = FusionRules.TryCross(mine, theirs, _settings.MinCrossAngle, out float2 point);
                if (last != FusionRejectReason.None) continue;

                if (!meter.ServerTrySpendAll()) return false;
                SpawnOrb(point, mine, theirs);
                Debug.Log($"[Fusion] client {OwnerClientId} + {partner.OwnerClientId} → {point}");
                return true;
            }
            Debug.Log($"[Fusion] client {OwnerClientId} 융합 실패: {last} → 일반 탄");
            return false;
        }

        // 서버: 교차점에 합체 구체. 두 탄은 각자 총구에서 출발해 날아온다 (모두 같은 시각으로 그린다)
        private void SpawnOrb(float2 point, in AimLine mine, in AimLine theirs)
        {
            Vector3 position = new Vector3(point.x, transform.position.y + _weapon.MuzzleHeight, point.y);
            FusionOrb orb = Instantiate(_orbPrefab, position, Quaternion.identity);
            orb.ServerInit(mine.Origin, theirs.Origin, mine.Direction + theirs.Direction, NetworkManager.ServerTime.Time);
            orb.NetworkObject.Spawn(destroyWithScene: true); // 활성 씬(행성)에 생겨 행성을 떠나면 함께 사라진다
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
            Vector3 dir = new Vector3(direction.x, 0f, direction.y);
            Vector3 start = new Vector3(p.x, p.y + _weapon.MuzzleHeight, p.z) + dir * _weapon.MuzzleDistance;
            line.SetPosition(0, start);
            line.SetPosition(1, start + dir * _weapon.Range);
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
