using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터 한 마리: 체력(서버가 <see cref="Health"/>로 계산, NetworkVariable로 동기화)과 피해 받기.
    /// 체력이 0이 되면 서버가 디스폰한다. 이동은 <see cref="EnemyMover"/>, 맞을 때 연출은 <see cref="EnemyHitFlash"/>.
    /// 실행: 판정 서버, 체력 표시 모두.
    /// </summary>
    public sealed class Enemy : NetworkBehaviour, IDamageable
    {
        [SerializeField] private EnemyData _data;

        private readonly NetworkVariable<int> _health = new NetworkVariable<int>();
        private Health _serverHealth;

        /// <summary>죽음. 디스폰 직전. 실행: 서버.</summary>
        public event Action<Enemy> ServerDied;

        /// <summary>체력이 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<int, int> HealthChanged;

        public EnemyData Data => _data;
        public int CurrentHealth => _health.Value;

        public override void OnNetworkSpawn()
        {
            _health.OnValueChanged += HandleHealthChanged;
            if (!IsServer) return;
            _serverHealth = new Health(_data.MaxHealth);
            _health.Value = _serverHealth.Current;
        }

        public override void OnNetworkDespawn() => _health.OnValueChanged -= HandleHealthChanged;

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
