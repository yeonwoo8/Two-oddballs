using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Level;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 플레이어 체력과 사망·부활. 규칙은 <see cref="Health"/>(순수 C#)를 서버가 쓰고, 값만 NetworkVariable로 동기화한다.
    ///   피해: 행성 위에 살아 있을 때만 (몬스터 공격, <see cref="EnemyAttack"/>). 아군 오사는 처음부터 없다 (탄·폭발은 몬스터만 본다).
    ///   사망: 바로 우주선 안 스폰 지점으로 옮기고 부활 대기 시작 → 과열 초기화, 인벤토리 비움. 융합 승인은 행성 밖이면 조준선이 무효라 저절로 풀린다.
    ///   부활: 대기(초안 5초)가 끝나면 체력 가득, 문으로 다시 출격 가능 (<see cref="Game.Ship.ExitRequestRules"/>).
    /// 실행: 판정·부활 서버, 체력·대기 표시 모두.
    /// </summary>
    [RequireComponent(typeof(PlayerLocation))]
    public sealed class PlayerHealth : NetworkBehaviour, IDamageable
    {
        private const float OccupiedRadius = 1f;

        [SerializeField] private PlayerHealthSettings _settings;

        private readonly NetworkVariable<int> _current = new NetworkVariable<int>();
        private readonly NetworkVariable<bool> _dead = new NetworkVariable<bool>();
        private readonly NetworkVariable<double> _respawnAt = new NetworkVariable<double>();

        private PlayerLocation _location;
        private PlayerShooter _shooter;
        private PlayerInventory _inventory;
        private Health _serverHealth;

        /// <summary>체력이 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<int, int> HealthChanged;

        /// <summary>죽음/부활 상태가 바뀜 (지금 죽었나). 실행: 모두, 로컬.</summary>
        public event Action<bool> DeadChanged;

        public int Current => _current.Value;
        public int Max => _settings.MaxHealth;
        public bool IsDead => _dead.Value;

        /// <summary>부활(다시 출격 가능)하는 서버 시각. 죽었을 때만 의미 있음.</summary>
        public double RespawnAt => _respawnAt.Value;

        private void Awake()
        {
            _location = GetComponent<PlayerLocation>();
            _shooter = GetComponent<PlayerShooter>();
            _inventory = GetComponent<PlayerInventory>();
            enabled = false; // 서버에서 부활 대기 중에만 Update
        }

        public override void OnNetworkSpawn()
        {
            _current.OnValueChanged += HandleHealthChanged;
            _dead.OnValueChanged += HandleDeadChanged;
            if (!IsServer) return;
            _serverHealth = new Health(_settings.MaxHealth);
            _current.Value = _serverHealth.Current;
        }

        public override void OnNetworkDespawn()
        {
            _current.OnValueChanged -= HandleHealthChanged;
            _dead.OnValueChanged -= HandleDeadChanged;
            enabled = false;
        }

        /// <summary>서버 전용. 행성 위에 살아 있을 때만 깎인다.</summary>
        public void ServerApplyDamage(in DamageInfo info)
        {
            if (!IsServer || _serverHealth == null || _dead.Value) return;
            if (_location.Place != PlayerPlace.OnPlanet) return;

            DamageResult result = _serverHealth.ApplyDamage(info.Amount);
            if (result.Applied == 0) return;
            _current.Value = _serverHealth.Current;
            if (result.Died) ServerDie();
        }

        // 서버: 우주선으로 옮기고 부활 대기
        private void ServerDie()
        {
            _dead.Value = true;
            _respawnAt.Value = NetworkManager.ServerTime.Time + _settings.RespawnWaitSeconds;
            if (_shooter != null) _shooter.ServerResetHeat();
            if (_inventory != null) _inventory.ServerClear(); // 들고 있던 보석·골드는 잃는다 (엔진에 넣어야 확정)

            SpawnPoint point = PickShipPoint();
            if (point != null) _location.ServerMoveTo(point.transform.position, point.transform.rotation, PlayerPlace.InShip);
            else Debug.LogError("[PlayerHealth] 우주선 씬에 SpawnPoint가 없음");

            Debug.Log($"[PlayerHealth] client {OwnerClientId} 사망 → 우주선, {_settings.RespawnWaitSeconds}초 뒤 출격 가능");
            enabled = true;
        }

        // 서버: 부활 대기
        private void Update()
        {
            if (!_dead.Value || NetworkManager.ServerTime.Time < _respawnAt.Value) return;
            _serverHealth.Reset();
            _current.Value = _serverHealth.Current;
            _dead.Value = false;
            enabled = false;
            Debug.Log($"[PlayerHealth] client {OwnerClientId} 부활 (체력 {_current.Value})");
        }

        // 플레이어는 Ship 씬에 산다 → 같은 씬의 스폰 지점 중 빈 곳 (사망 때만, 드문 이벤트라 목록 생성 허용)
        private SpawnPoint PickShipPoint()
        {
            var points = new List<SpawnPoint>();
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                points.AddRange(root.GetComponentsInChildren<SpawnPoint>());
            if (points.Count == 0) return null;

            var positions = new List<float3>(points.Count);
            foreach (SpawnPoint p in points) positions.Add(p.transform.position);
            var occupants = new List<float3>();
            foreach (PlayerAvatar other in PlayerAvatar.All)
                if (other.gameObject != gameObject) occupants.Add(other.transform.position);

            int index = SpawnPointPicker.PickIndex(positions, occupants, OccupiedRadius);
            return points[index >= 0 ? index : 0];
        }

        private void HandleHealthChanged(int previous, int current) => HealthChanged?.Invoke(previous, current);

        private void HandleDeadChanged(bool previous, bool current) => DeadChanged?.Invoke(current);
    }
}
