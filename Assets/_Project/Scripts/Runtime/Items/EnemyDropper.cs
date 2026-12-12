using Game.Level;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using Random = Unity.Mathematics.Random;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터가 죽으면 드롭 테이블을 추첨해(<see cref="DropRoller"/>) 아이템 종류마다 뭉치 하나씩 주변에 떨군다.
    /// 랜덤은 서버에서만 (시드는 서버가 한 번 정한다).
    /// 실행: 서버.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyDropper : NetworkBehaviour
    {
        private const int MaxResults = 8;
        private const float GroundSampleRadius = 1.5f;

        [SerializeField] private DropTable _table;
        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private LootSettings _settings;

        // 모든 몬스터가 같은 서버 랜덤을 이어 쓴다
        private static Random _rng = new Random((uint)System.Environment.TickCount | 1u);
        private static readonly DropResult[] _results = new DropResult[MaxResults];

        private Enemy _enemy;

        private void Awake() => _enemy = GetComponent<Enemy>();

        public override void OnNetworkSpawn()
        {
            if (IsServer) _enemy.ServerDied += HandleDied;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) _enemy.ServerDied -= HandleDied;
        }

        private void HandleDied(Enemy enemy)
        {
            PickupPool pool = PickupPool.Current;
            if (_table == null || pool == null) return;

            int n = DropRoller.Roll(_table.GetEntries(_catalog), ref _rng, _results);
            Vector3 center = transform.position;
            for (int i = 0; i < n; i++)
            {
                // 뭉치끼리 겹치지 않게 원 둘레에 나눠 놓고, 장애물 속이면 가까운 바닥으로
                float angle = (i / (float)n + _rng.NextFloat(0f, 0.15f)) * Mathf.PI * 2f;
                float radius = n == 1 ? 0f : _settings.ScatterRadius;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, GroundSampleRadius, NavMesh.AllAreas)) pos = hit.position;
                pos = PlanetGround.PointAbove(new float2(pos.x, pos.z), 0f); // NavMesh 높이는 근삿값이라 땅 공식으로
                pool.ServerSpawn(_results[i].ItemId, _results[i].Count, pos);
            }
        }
    }
}
