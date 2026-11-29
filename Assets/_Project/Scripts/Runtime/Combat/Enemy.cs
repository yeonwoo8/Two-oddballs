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
    /// 실행: 판정 서버, 체력 표시·표적 등록 모두.
    /// </summary>
    public sealed class Enemy : NetworkBehaviour, IDamageable, IBoltTarget
    {
        [SerializeField] private EnemyData _data;

        private readonly NetworkVariable<int> _health = new NetworkVariable<int>();
        private Health _serverHealth;

        /// <summary>죽음. 디스폰 직전. 실행: 서버.</summary>
        public event Action<Enemy> ServerDied;

        /// <summary>
        /// 디스폰됨 (죽음, 씬 언로드, 직접 디스폰 모두). 스포너는 이걸로 목록에서 뺀다 — 죽음만 들으면 다른 경로로 사라진 몬스터를 계속 붙잡는다.
        /// 실행: 서버.
        /// </summary>
        public event Action<Enemy> ServerDespawned;

        /// <summary>체력이 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<int, int> HealthChanged;

        /// <summary>내 화면 시뮬레이션에서 탄이 맞음 (서버 확인 전 연출용). 실행: 클라이언트, 로컬.</summary>
        public event Action PredictedHit;

        public EnemyData Data => _data;
        public int CurrentHealth => _health.Value;

        public float2 BoltTargetPosition => new float2(transform.position.x, transform.position.z);
        public float BoltTargetRadius => _data.Radius;
        public bool IsBoltTargetActive => IsSpawned && _health.Value > 0;

        public override void OnNetworkSpawn()
        {
            _health.OnValueChanged += HandleHealthChanged;
            BoltTargets.Register(this);
            if (!IsServer) return;
            _serverHealth = new Health(_data.MaxHealth);
            _health.Value = _serverHealth.Current;
        }

        public override void OnNetworkDespawn()
        {
            _health.OnValueChanged -= HandleHealthChanged;
            BoltTargets.Unregister(this);
            if (IsServer) ServerDespawned?.Invoke(this);
        }

        public void HandleBoltHit(in BoltHit hit)
        {
            if (!IsServer)
            {
                PredictedHit?.Invoke(); // 체력은 서버 값만 쓴다
                return;
            }

            // 확인을 먼저 보낸다: 이 피해로 죽으면 디스폰돼서 RPC를 못 보낸다
            ConfirmHitRpc(hit.Shooter, hit.ShotId, hit.Point);
            ServerApplyDamage(new DamageInfo(hit.Damage, hit.Shooter, hit.Point));
        }

        // 클라: 서버에서 맞은 탄을 그 자리에서 끝낸다 (예측으로 이미 끝났으면 아무 일 없음)
        [Rpc(SendTo.NotServer)]
        private void ConfirmHitRpc(ulong shooter, ushort shotId, Vector3 point) => BoltRequests.Remove(shooter, shotId);

        public void ServerApplyDamage(in DamageInfo info)
        {
            if (!IsServer || _serverHealth == null) return;

            DamageResult result = _serverHealth.ApplyDamage(info.Amount);
            if (result.Applied == 0) return;
            _health.Value = _serverHealth.Current;

            if (!result.Died) return;
            ServerDied?.Invoke(this);
            NetworkObject.Despawn(destroy: true);
        }

        private void HandleHealthChanged(int previous, int current) => HealthChanged?.Invoke(previous, current);
    }
}
