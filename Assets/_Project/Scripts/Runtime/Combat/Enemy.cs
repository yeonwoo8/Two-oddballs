using System.Collections.Generic;
using System;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터 한 마리: 체력(서버가 <see cref="Health"/>로 계산, NetworkVariable로 동기화)과 피해 받기.
    /// 체력이 0이 되면 서버가 디스폰한다. 이동은 <see cref="EnemyMover"/>, 맞을 때 연출은 <see cref="EnemyHitFlash"/>.
    /// 에너지탄 표적(<see cref="IBoltTarget"/>): 서버 시뮬레이션에서 맞으면 피해 + 클라에 확인, 클라 시뮬레이션에서 맞으면 예측 연출만.
    /// 두 색 반응(<see cref="ReactionRules"/>): 맞으면 쏜 사람 색 표식, 다른 색 표식이 있으면 반응 폭발 + 공명 게이지 충전.
    /// 실행: 판정 서버, 체력 표시·표적 등록 모두.
    /// </summary>
    public sealed class Enemy : NetworkBehaviour, IDamageable, IBoltTarget
    {
        private static readonly List<Enemy> _active = new List<Enemy>();

        /// <summary>이 컴퓨터에 스폰된 몬스터들 (체력 바 등 HUD가 읽는다).</summary>
        public static IReadOnlyList<Enemy> Active => _active;

        [SerializeField] private EnemyData _data;
        [SerializeField] private ReactionSettings _reaction;
        [SerializeField] private FusionBlastView _reactionBlastPrefab;

        private readonly NetworkVariable<int> _health = new NetworkVariable<int>();
        private Health _serverHealth;
        // 표식: 색은 모두에게(몸의 고리 표시), 반응 쿨타임은 서버만
        private readonly NetworkVariable<int> _markColor = new NetworkVariable<int>(ReactionRules.NoColor);
        private readonly NetworkVariable<double> _markExpiresAt = new NetworkVariable<double>();
        private ReactionMark _serverMark = ReactionMark.None;

        /// <summary>죽음. 디스폰 직전. 실행: 서버.</summary>
        public event Action<Enemy> ServerDied;

        /// <summary>
        /// 죽음 (쓰러지는 연출용)과, 맞힌 탄이 이 화면에서 닿기까지 남은 시간(초, 호스트는 0). 디스폰 직전, 아직 모양이 남아 있을 때.
        /// 실행: 모두, 로컬.
        /// </summary>
        public static event Action<Enemy, float> LocalDied;

        /// <summary>
        /// 디스폰됨 (죽음, 씬 언로드, 직접 디스폰 모두). 스포너는 이걸로 목록에서 뺀다 — 죽음만 들으면 다른 경로로 사라진 몬스터를 계속 붙잡는다.
        /// 실행: 서버.
        /// </summary>
        public event Action<Enemy> ServerDespawned;

        /// <summary>체력이 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<int, int> HealthChanged;

        /// <summary>엘리트를 쓰러뜨림 (나중에 엘리트 도전 레버 해금). 실행: 서버.</summary>
        public static event Action<Enemy> ServerEliteDefeated;

        /// <summary>이 몬스터에 반응이 터짐 (등·옆에서 맞았나). 실행: 서버.</summary>
        public event Action<bool> ServerReacted;

        /// <summary>탄이 앞 갑옷에 튕김 (맞은 자리). 실행: 모두, 로컬 연출.</summary>
        public static event Action<Vector3> LocalDeflected;

        /// <summary>내 화면 시뮬레이션에서 탄이 맞음 (서버 확인 전 연출용). 실행: 클라이언트, 로컬.</summary>
        public event Action PredictedHit;

        public EnemyData Data => _data;
        public int CurrentHealth => _health.Value;
        public int MaxHealth => _data.MaxHealth;

        /// <summary>지금 표식 색(스킨 번호, 없으면 <see cref="ReactionRules.NoColor"/>)과 사라지는 서버 시각. 표시용.</summary>
        public int MarkColor => _markColor.Value;
        public double MarkExpiresAt => _markExpiresAt.Value;

        /// <summary>지금 보이는 표식 색 (만료됐으면 <see cref="ReactionRules.NoColor"/>). 표시용, 서버 시각 기준.</summary>
        public int VisibleMarkColor(double serverTime) =>
            _markColor.Value != ReactionRules.NoColor && serverTime < _markExpiresAt.Value ? _markColor.Value : ReactionRules.NoColor;

        public float2 BoltTargetPosition => new float2(transform.position.x, transform.position.z);
        public float BoltTargetRadius => _data.Radius;
        public bool IsBoltTargetActive => IsSpawned && _health.Value > 0;
        public ulong BoltTargetId => NetworkObjectId;

        // 클라: 서버가 확인한 탄이 이 화면에서 닿는 때
        private float _hitArrivesAt = float.NegativeInfinity;

        /// <summary>서버가 확인한 탄이 아직 날아오는 중인가 (번쩍임은 닿을 때 한 번). 실행: 클라이언트.</summary>
        public bool IsConfirmedHitIncoming => Time.time < _hitArrivesAt;

        public override void OnNetworkSpawn()
        {
            _health.OnValueChanged += HandleHealthChanged;
            BoltTargets.Register(this);
            _active.Add(this);
            if (!IsServer) return;
            _serverHealth = new Health(_data.MaxHealth);
            _health.Value = _serverHealth.Current;
        }

        public override void OnNetworkDespawn()
        {
            _health.OnValueChanged -= HandleHealthChanged;
            BoltTargets.Unregister(this);
            _active.Remove(this);
            if (IsServer) ServerDespawned?.Invoke(this);
        }

        public void HandleBoltHit(in BoltHit hit)
        {
            bool front = IsFrontHit(hit.Point);
            if (front) LocalDeflected?.Invoke(hit.Point);
            if (!IsServer)
            {
                PredictedHit?.Invoke(); // 체력은 서버 값만 쓴다
                return;
            }

            // 확인을 먼저 보낸다: 이 피해로 죽으면 디스폰돼서 RPC를 못 보낸다
            ConfirmHitRpc(hit.Shooter, hit.ShotId, hit.Point);

            ReactionOutcome outcome = ReactionRules.OnHit(ref _serverMark, hit.ColorIndex, NetworkManager.ServerTime.Time, _reaction.ToParams());
            _markColor.Value = _serverMark.Color;
            _markExpiresAt.Value = _serverMark.ExpiresAt;
            if (outcome == ReactionOutcome.Reacted) ServerReact(hit, front);

            int damage = FrontArmorRules.Damage(hit.Damage, _data.FrontDamageReduction, front); // 표식·반응은 정면에서도 그대로
            ServerApplyDamage(new DamageInfo(damage, hit.Shooter, hit.Point)); // 반응 폭발로 이미 죽었으면 무시된다
        }

        private bool IsFrontHit(Vector3 point)
        {
            Vector3 forward = transform.forward;
            return FrontArmorRules.IsFront(math.normalizesafe(new float2(forward.x, forward.z)), BoltTargetPosition,
                new float2(point.x, point.z), _data.FrontHalfAngle);
        }

        /// <summary>반응 쿨타임을 없앤다 (돌진 준비를 늘 끊을 수 있게). 실행: 서버.</summary>
        public void ServerClearReactionCooldown() => ReactionRules.ClearCooldown(ref _serverMark);

        // 반응 폭발: 연출 RPC(디스폰 전에) → 게이지 알림 → 주변 피해(이 몬스터 포함)
        private void ServerReact(in BoltHit hit, bool front)
        {
            ServerReacted?.Invoke(!front); // 폭발 피해로 죽어 디스폰되기 전에
            Vector3 center = new Vector3(transform.position.x, hit.Point.y, transform.position.z);
            ReactionBlastRpc(center);
            ReactionEvents.RaiseServerReacted(center, hit.Shooter);
            AreaDamage.ServerApply(BoltTargetPosition, center.y, _reaction.BlastRadius, _reaction.BlastDamage, hit.Shooter);
        }

        [Rpc(SendTo.Everyone)]
        private void ReactionBlastRpc(Vector3 center) =>
            Instantiate(_reactionBlastPrefab, center, Quaternion.identity).Play(_reaction.BlastRadius, _reaction.BlastColor);

        // 클라: 서버에서 맞은 탄을 맞은 자리까지 마저 날린다 (예측으로 이미 끝났으면 아무 일 없음).
        // 지연 보정으로 서버 탄이 앞서 있어 이 알림은 보통 내 탄이 닿기 직전에 온다 → 바로 지우면 명중 연출이 안 나온다
        [Rpc(SendTo.NotServer)]
        private void ConfirmHitRpc(ulong shooter, ushort shotId, Vector3 point)
        {
            float wait = BoltRequests.Confirm(new BoltConfirm(shooter, shotId, this, point));
            if (wait > 0f) _hitArrivesAt = Time.time + wait;
        }

        public void ServerApplyDamage(in DamageInfo info)
        {
            if (!IsServer || _serverHealth == null) return;

            DamageResult result = _serverHealth.ApplyDamage(info.Amount);
            if (result.Applied == 0) return;
            _health.Value = _serverHealth.Current;

            if (!result.Died) return;
            ServerDied?.Invoke(this);
            if (_data.IsElite) ServerEliteDefeated?.Invoke(this);
            DiedRpc(); // 디스폰 전에 보낸다 (같은 순서로 도착 → 클라는 모양이 있을 때 받는다)
            NetworkObject.Despawn(destroy: true);
        }

        // 모두: 쓰러지는 복사본을 띄우게 알린다 (몸은 바로 디스폰된다)
        [Rpc(SendTo.Everyone)]
        private void DiedRpc() => LocalDied?.Invoke(this, Mathf.Max(0f, _hitArrivesAt - Time.time));

        private void HandleHealthChanged(int previous, int current) => HealthChanged?.Invoke(previous, current);
    }
}
