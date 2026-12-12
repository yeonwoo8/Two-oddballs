using System.Collections.Generic;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 행성 씬에 두는 몬스터 스포너. 행성에 누군가 있으면 최대 수까지 간격을 두고 채운다 (<see cref="EnemySpawnRules"/>).
    /// 몬스터는 활성 씬(이 행성)에 스폰되어 행성을 떠나면 씬과 함께 사라진다.
    /// 실행: 서버.
    /// </summary>
    public sealed class EnemySpawner : NetworkBehaviour
    {
        [SerializeField] private Enemy _enemyPrefab;
        [SerializeField] private Transform[] _spawnPoints;
        [SerializeField, Min(0)] private int _maxAlive = 3;
        [Tooltip("한 마리 낸 뒤(또는 죽은 뒤) 다음까지 (초)")]
        [SerializeField, Min(0f)] private float _spawnInterval = 2f;
        [Tooltip("빈 행성에 누군가 내린 뒤 첫 마리까지 (초). 엘리트는 길게")]
        [SerializeField, Min(0f)] private float _firstDelay;
        [Tooltip("디버그: 몬스터가 움직이지 않는다 (탄 명중 테스트용)")]
        [SerializeField] private bool _frozen;

        private readonly List<Enemy> _alive = new List<Enemy>();
        private readonly List<float2> _positions = new List<float2>();
        private int _nextPoint;
        private double _nextSpawnTime;
        private bool _wasOnPlanet;

        /// <summary>지금 살아 있는 몬스터 수 (확인용).</summary>
        public int AliveCount => _alive.Count;

        /// <summary>스폰 지점 (레벨 검증용).</summary>
        public IReadOnlyList<Transform> SpawnPoints => _spawnPoints;

        private void Awake() => enabled = false;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _nextSpawnTime = Time.timeAsDouble;
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            enabled = false;
            foreach (Enemy e in _alive)
                if (e != null) e.ServerDespawned -= HandleDespawned;
            _alive.Clear();
        }

        private void Update()
        {
            // 밀어내기용 위치 목록: 다른 스포너의 몬스터도 포함 (몬스터들이 같은 리스트를 읽는다)
            _positions.Clear();
            IReadOnlyList<Enemy> all = Enemy.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Vector3 p = all[i].transform.position;
                _positions.Add(new float2(p.x, p.z));
            }

            bool onPlanet = PlayerAvatar.AnyOnPlanet();
            _nextSpawnTime = EnemySpawnRules.NextAfterLanding(_nextSpawnTime, _wasOnPlanet, onPlanet, Time.timeAsDouble, _firstDelay);
            _wasOnPlanet = onPlanet;
            if (!EnemySpawnRules.ShouldSpawn(_alive.Count, _maxAlive, onPlanet, Time.timeAsDouble, _nextSpawnTime)) return;
            Spawn();
        }

        private void Spawn()
        {
            if (_spawnPoints.Length == 0) return;
            Transform point = _spawnPoints[_nextPoint];
            _nextPoint = (_nextPoint + 1) % _spawnPoints.Length;

            Enemy enemy = Instantiate(_enemyPrefab, point.position, point.rotation);
            enemy.GetComponent<EnemyMover>().ServerInit(_positions, _frozen);
            enemy.ServerDespawned += HandleDespawned;
            enemy.NetworkObject.Spawn(destroyWithScene: true);
            _alive.Add(enemy);
            _nextSpawnTime = Time.timeAsDouble + _spawnInterval;
        }

        // 죽음뿐 아니라 어떤 이유로든 디스폰되면 목록에서 뺀다
        private void HandleDespawned(Enemy enemy)
        {
            enemy.ServerDespawned -= HandleDespawned;
            _alive.Remove(enemy);
            _nextSpawnTime = math.max(_nextSpawnTime, Time.timeAsDouble + _spawnInterval);
        }
    }
}
