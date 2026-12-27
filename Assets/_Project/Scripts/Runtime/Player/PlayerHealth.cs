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
        private PlayerRoller _roller;
        private Health _serverHealth;
        private int _serverDodged;
        private readonly DeferredDamage _deferred = new DeferredDamage(); // 서버: 판정을 미뤄 둔 피해 (게스트 구르기 지연 보정)

        /// <summary>체력이 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<int, int> HealthChanged;

        /// <summary>죽음/부활 상태가 바뀜 (지금 죽었나). 실행: 모두, 로컬.</summary>
        public event Action<bool> DeadChanged;

        /// <summary>회복함 (회복한 양: 캡슐·회복초). 연출용. 부활·재접속은 아니다. 실행: 모두, 로컬.</summary>
        public event Action<int> Healed;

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
            _roller = GetComponent<PlayerRoller>();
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

        /// <summary>
        /// 서버 전용. 행성 위에 살아 있을 때만 깎인다. 맞은 순간 구르기 무적이면 무시.
        /// 게스트는 구르기 알림이 늦게 오므로 판정을 그 지연만큼 미룬다(<see cref="PlayerRoller.ServerDamageDelay"/>, 호스트는 바로).
        /// 대가: 게스트 체력 바가 최대 그만큼 늦게 준다.
        /// </summary>
        public void ServerApplyDamage(in DamageInfo info)
        {
            if (!IsServer || _serverHealth == null || _dead.Value) return;
            if (_location.Place != PlayerPlace.OnPlanet) return;

            double now = NetworkManager.ServerTime.Time;
            float delay = _roller != null ? _roller.ServerDamageDelay() : 0f;
            if (delay > 0f && _deferred.TryAdd(now, now + delay, info.Amount))
            {
                enabled = true; // Update에서 기한이 오면 판정
                return;
            }
            ServerResolve(now, info.Amount);
        }

        // 서버: 맞은 시각 기준으로 판정 (그사이 도착한 구르기도 본다)
        private void ServerResolve(double strikeTime, int amount)
        {
            if (_dead.Value || _location.Place != PlayerPlace.OnPlanet) return; // 그사이 죽었거나 우주선으로 감
            if (_roller != null && _roller.ServerIsInvulnerable(strikeTime))
            {
                _serverDodged++;
                Debug.Log($"[PlayerHealth] client {OwnerClientId} 구르기 무적으로 피함: 피해 {amount} 무시 (누적 {_serverDodged})");
                return;
            }

            DamageResult result = _serverHealth.ApplyDamage(amount);
            if (result.Applied == 0) return;
            _current.Value = _serverHealth.Current;
            if (result.Died) ServerDie();
        }

        // 서버: 우주선으로 옮기고 부활 대기
        private void ServerDie()
        {
            _deferred.Clear(); // 남은 피해는 버린다 (이미 죽었다)
            _dead.Value = true;
            _respawnAt.Value = NetworkManager.ServerTime.Time + _settings.RespawnWaitSeconds;
            if (_shooter != null) _shooter.ServerResetHeat();
            if (_inventory != null) _inventory.ServerClear(); // 들고 있던 보석·골드는 잃는다 (엔진에 넣어야 확정)

            SpawnPoint point = ServerPickShipPoint();
            if (point != null) _location.ServerMoveTo(point.transform.position, point.transform.rotation, PlayerPlace.InShip);
            else Debug.LogError("[PlayerHealth] 우주선 씬에 SpawnPoint가 없음");

            Debug.Log($"[PlayerHealth] client {OwnerClientId} 사망 → 우주선, {_settings.RespawnWaitSeconds}초 뒤 출격 가능");
            enabled = true;
        }

        // 서버: 미뤄 둔 피해 판정, 부활 대기. 둘 다 없으면 꺼진다.
        private void Update()
        {
            double now = NetworkManager.ServerTime.Time;
            while (_deferred.TryTakeDue(now, out double strikeTime, out int amount)) ServerResolve(strikeTime, amount);

            if (_dead.Value && now >= _respawnAt.Value)
            {
                _serverHealth.Reset();
                _current.Value = _serverHealth.Current;
                _dead.Value = false;
                Debug.Log($"[PlayerHealth] client {OwnerClientId} 부활 (체력 {_current.Value})");
            }
            enabled = _dead.Value || _deferred.Count > 0;
        }

        /// <summary>회복한다 (캡슐·회복초). 반환: 실제로 오른 양 (가득 찼거나 죽었으면 0). 실행: 서버.</summary>
        public int ServerHeal(int amount)
        {
            if (!IsServer || _serverHealth == null || _dead.Value) return 0;
            int healed = _serverHealth.Heal(amount);
            if (healed <= 0) return 0;
            _current.Value = _serverHealth.Current;
            HealedRpc(healed);
            return healed;
        }

        [Rpc(SendTo.Everyone)]
        private void HealedRpc(int amount) => Healed?.Invoke(amount);

        /// <summary>재접속한 사람의 체력을 되돌린다 (스폰 직후). 실행: 서버.</summary>
        public void ServerRestore(int health)
        {
            if (!IsServer || _serverHealth == null) return;
            _serverHealth.Reset();
            _serverHealth.ApplyDamage(_serverHealth.Max - Mathf.Clamp(health, 1, _serverHealth.Max));
            _current.Value = _serverHealth.Current;
        }

        /// <summary>체력을 가득 채운다 (측정·디버그용. 귀환해도 회복하지 않는다). 죽어 있으면 부활 대기가 맡으므로 무시. 실행: 서버.</summary>
        public void ServerRestoreFull()
        {
            if (!IsServer || _serverHealth == null || _dead.Value) return;
            _serverHealth.Reset();
            _current.Value = _serverHealth.Current;
        }

        /// <summary>
        /// 플레이어는 Ship 씬에 산다 → 같은 씬의 스폰 지점 중 다른 사람이 없는 곳 (사망·귀환 때만, 드문 이벤트라 목록 생성 허용).
        /// 실행: 서버.
        /// </summary>
        public SpawnPoint ServerPickShipPoint()
        {
            var occupants = new List<float3>();
            foreach (PlayerAvatar other in PlayerAvatar.All)
                if (other.gameObject != gameObject) occupants.Add(other.transform.position);
            return SpawnPoint.PickFree(gameObject.scene, occupants, OccupiedRadius);
        }

        private void HandleHealthChanged(int previous, int current) => HealthChanged?.Invoke(previous, current);

        private void HandleDeadChanged(bool previous, bool current) => DeadChanged?.Invoke(current);
    }
}
