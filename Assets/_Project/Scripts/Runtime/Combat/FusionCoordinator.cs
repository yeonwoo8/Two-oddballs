using System;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>두 화면에 보내는 승인 상태 (번호, 교차점, 유효).</summary>
    public struct FusionApprovalState : INetworkSerializable, IEquatable<FusionApprovalState>
    {
        public uint Id;
        public Vector2 Point;
        public bool Active;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Point);
            serializer.SerializeValue(ref Active);
        }

        public bool Equals(FusionApprovalState other) => Id == other.Id && Point == other.Point && Active == other.Active;
    }

    /// <summary>
    /// 융합 승인 담당 (세션당 하나, 상주하는 Ship 씬). 판단하는 곳을 한 곳으로 모은다.
    ///   서버: 일정 간격으로 조준 중인 두 사람의 조준선(서버가 받은 입력) + 공명 게이지로 교차를 확인 → 승인 갱신(<see cref="FusionApprovalRules"/>)
    ///         → 승인 상태를 NetworkVariable 하나로 두 화면에. 발사 요청은 승인 번호로만 받고, 한 번만 소모해 구체를 만든다.
    ///   클라: 승인이 오면 교차점 고리를 채운다(서버가 확인한 것만 채워지므로 "보이면 된다").
    /// 실행: 판단 서버, 승인 표시 모두.
    /// </summary>
    public sealed class FusionCoordinator : NetworkBehaviour
    {
        [SerializeField] private FusionSettings _settings;
        [SerializeField] private WeaponData _weapon;
        [SerializeField] private FusionOrb _orbPrefab;

        private readonly NetworkVariable<FusionApprovalState> _state = new NetworkVariable<FusionApprovalState>();

        // 서버
        private FusionApproval _approval;
        private uint _lastIssuedId;
        private float _nextEvaluateTime;
        private PlayerFusionAim _approvedA, _approvedB;

        /// <summary>지금 세션의 승인 담당 (없으면 null). 세션당 하나인 공용 상태라 정적 접근 하나만 둔다.</summary>
        public static FusionCoordinator Current { get; private set; }

        /// <summary>승인 상태가 바뀜. 실행: 모두, 로컬 (효과음 등).</summary>
        public event Action<FusionApprovalState> ApprovalChanged;

        /// <summary>이 화면이 아는 승인 (서버가 확인한 것).</summary>
        public bool TryGetApproval(out uint id, out float2 point)
        {
            FusionApprovalState s = _state.Value;
            id = s.Active ? s.Id : 0u;
            point = s.Point;
            return s.Active;
        }

        public override void OnNetworkSpawn()
        {
            Current = this;
            _state.OnValueChanged += HandleStateChanged;
            enabled = IsServer;
        }

        public override void OnNetworkDespawn()
        {
            _state.OnValueChanged -= HandleStateChanged;
            if (Current == this) Current = null;
        }

        private void Awake() => enabled = false;

        private void Update()
        {
            if (Time.time < _nextEvaluateTime) return;
            _nextEvaluateTime = Time.time + _settings.ApprovalInterval;
            ServerEvaluate();
        }

        // 서버: 지금 승인할 수 있는지 확인하고 승인 상태를 갱신한다
        private void ServerEvaluate()
        {
            bool valid = TryFindCrossing(out float2 point, out PlayerFusionAim a, out PlayerFusionAim b);
            if (valid)
            {
                _approvedA = a;
                _approvedB = b;
            }
            bool changed = FusionApprovalRules.Update(ref _approval, valid, point, NetworkManager.ServerTime.Time,
                _settings.ApprovalHoldSeconds, _settings.ApprovalPointEpsilon, ref _lastIssuedId);
            if (changed) Publish();
        }

        // 조준 중인 두 사람 + 공명 가득 + 떠 있는 구체 없음 + 교차 조건
        private bool TryFindCrossing(out float2 point, out PlayerFusionAim a, out PlayerFusionAim b)
        {
            point = float2.zero;
            a = b = null;
            ResonanceMeter meter = ResonanceMeter.Current;
            if (meter == null || !meter.IsFull || FusionOrb.Active.Count > 0) return false;

            var all = PlayerFusionAim.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].TryGetAimLine(out AimLine first)) continue;
                for (int j = i + 1; j < all.Count; j++)
                {
                    if (!all[j].TryGetAimLine(out AimLine second)) continue;
                    if (FusionRules.TryCross(first, second, _settings.MinCrossAngle, out point) != FusionRejectReason.None) continue;
                    a = all[i];
                    b = all[j];
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 서버: 승인 번호로 온 발사 요청. 실패(지난·이미 쓴 번호, 승인받지 않은 사람, 조준 해제, 게이지 부족, 구체가 이미 있음)면
        /// 아무 상태도 바꾸지 않고 false → 호출한 쪽이 일반 탄으로 처리.
        /// 확인을 모두 먼저 하고 통과했을 때만 번호 소모·공명 사용·구체 생성을 한꺼번에 한다
        /// (예전엔 번호부터 소모해, 뒤 확인이 실패하면 고리만 사라지고 구체는 안 생길 수 있었다).
        /// </summary>
        public bool ServerTryConsume(uint approvalId, PlayerFusionAim shooter)
        {
            if (!IsServer || shooter == null) return false;
            ulong requester = shooter.OwnerClientId;

            ResonanceMeter meter = ResonanceMeter.Current;
            FusionFireReject reject = FusionApprovalRules.CheckFire(_approval, approvalId,
                shooterIsApproved: shooter == _approvedA || shooter == _approvedB,
                shooterIsAiming: shooter.IsAiming,
                gaugeFull: meter != null && meter.IsFull,
                orbActive: FusionOrb.Active.Count > 0);
            if (reject != FusionFireReject.None)
            {
                Debug.Log($"[Fusion] client {requester} 승인 #{approvalId} 거부: {reject} → 일반 탄");
                return false;
            }

            // 여기부터는 실패하지 않는다
            FusionApprovalRules.TryConsume(ref _approval, approvalId);
            meter.ServerTrySpendAll();
            Publish(); // 승인 사라짐 → 두 화면의 고리도 비움
            SpawnOrb(_approval.Point, requester);
            Debug.Log($"[Fusion] client {requester} 승인 #{approvalId} 사용 → 구체 {_approval.Point}");
            return true;
        }

        // 교차점에 합체 구체. 두 탄은 승인된 두 사람의 총구에서 날아온다
        private void SpawnOrb(float2 point, ulong fuserClientId)
        {
            float2 originA = Muzzle(_approvedA, point);
            float2 originB = Muzzle(_approvedB, point);
            float height = (_approvedA != null ? _approvedA.transform.position.y : 0f) + _weapon.MuzzleHeight;
            FusionOrb orb = Instantiate(_orbPrefab, new Vector3(point.x, height, point.y), Quaternion.identity);
            orb.ServerInit(originA, originB, (point - originA) + (point - originB), NetworkManager.ServerTime.Time, fuserClientId);
            orb.NetworkObject.Spawn(destroyWithScene: true); // 활성 씬(행성)에 생겨 행성을 떠나면 함께 사라진다
        }

        // 총구 위치 (조준을 막 풀었으면 몸 위치에서 교차점 쪽으로)
        private float2 Muzzle(PlayerFusionAim player, float2 point)
        {
            if (player == null) return point;
            if (player.TryGetAimLine(out AimLine line)) return line.Origin;
            Vector3 p = player.transform.position;
            float2 body = new float2(p.x, p.z);
            return body + math.normalizesafe(point - body) * _weapon.MuzzleDistance;
        }

        private void Publish() => _state.Value = new FusionApprovalState
        {
            Id = _approval.Id,
            Point = _approval.Point,
            Active = _approval.Active,
        };

        private void HandleStateChanged(FusionApprovalState previous, FusionApprovalState current) => ApprovalChanged?.Invoke(current);
    }
}
