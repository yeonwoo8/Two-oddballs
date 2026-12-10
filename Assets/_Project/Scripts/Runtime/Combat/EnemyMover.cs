using System.Collections.Generic;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터 이동: 경로(꺾이는 점들)는 NavMesh에 묻고, 속도는 직접 정한다(<see cref="EnemySteering"/>, 순수 C#).
    /// NavMeshAgent를 쓰지 않는 이유: 이동을 Agent가 쥐면 넉백·저속 같은 효과가 Agent와 싸운다.
    /// 위치 동기화는 NetworkTransform(서버 권한)이 한다.
    /// 실행: 서버. 클라이언트에서는 꺼진다.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyMover : NetworkBehaviour
    {
        private const int MaxCorners = 16;
        // 꺾이는 점에 이만큼 가까워지면 다음 점으로 (m)
        private const float CornerReachDistance = 0.3f;
        // 대상 위치를 NavMesh 위로 옮길 때 찾는 반경 (m)
        private const float SampleRadius = 2f;

        private Enemy _enemy;
        private EnemyAttack _attack;
        private SteeringParams _steering;
        private NavMeshPath _path;
        private readonly Vector3[] _corners = new Vector3[MaxCorners];
        private readonly List<float3> _candidates = new List<float3>(4);
        private int _cornerCount;
        private int _cornerIndex;
        private float _nextRepathTime;
        private bool _hasTarget;
        private Vector3 _target;

        private IReadOnlyList<float2> _neighbors = System.Array.Empty<float2>();
        private bool _frozen;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _attack = GetComponent<EnemyAttack>();
            enabled = false;
        }

        /// <summary>서버: 스폰 직전에 스포너가 넘겨준다. 다른 몬스터 위치(밀어내기)와 디버그용 멈춤.</summary>
        public void ServerInit(IReadOnlyList<float2> neighborPositions, bool frozen)
        {
            _neighbors = neighborPositions;
            _frozen = frozen;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _steering = _enemy.Data.ToSteering();
            _path = new NavMeshPath();
            enabled = true;
        }

        public override void OnNetworkDespawn() => enabled = false;

        private void Update()
        {
            if (_frozen) return;
            if (_attack != null && _attack.IsWindingUp) return; // 예고 중엔 제자리 (피할 틈, 젖히는 동작이 읽히게)

            if (Time.time >= _nextRepathTime)
            {
                _nextRepathTime = Time.time + _enemy.Data.RepathInterval;
                Repath();
            }

            Vector3 position = transform.position;
            float2 here = new float2(position.x, position.z);
            float2 waypoint = here;
            float distanceToTarget = 0f;
            if (_hasTarget)
            {
                while (_cornerIndex < _cornerCount - 1 && DistanceXZ(position, _corners[_cornerIndex]) < CornerReachDistance)
                    _cornerIndex++;
                Vector3 corner = _cornerCount > 0 ? _corners[_cornerIndex] : _target;
                waypoint = new float2(corner.x, corner.z);
                distanceToTarget = DistanceXZ(position, _target);
            }

            float2 velocity = EnemySteering.Velocity(here, waypoint, distanceToTarget, _neighbors, _steering);
            if (math.lengthsq(velocity) < 1e-6f) return;

            Vector3 step = new Vector3(velocity.x, 0f, velocity.y) * Time.deltaTime;
            Vector3 next = position + step;
            // 밀어내기로 NavMesh 밖(장애물 속, 행성 밖)으로 나가지 않게: 막히면 경계에서 멈춘다
            if (NavMesh.Raycast(position, next, out NavMeshHit hit, NavMesh.AllAreas)) next = hit.position;
            transform.SetPositionAndRotation(next, Quaternion.LookRotation(step));
        }

        // 행성에 있는 가장 가까운 플레이어까지 경로를 다시 구한다
        private void Repath()
        {
            _candidates.Clear();
            foreach (PlayerAvatar player in PlayerAvatar.All)
            {
                if (player.Location.Place != PlayerPlace.OnPlanet || player.Health.IsDead) continue;
                _candidates.Add(player.transform.position);
            }

            int index = ChaseTargetPicker.PickNearest(transform.position, _candidates);
            _hasTarget = index >= 0;
            _cornerCount = 0;
            _cornerIndex = 0;
            if (!_hasTarget) return;

            _target = _candidates[index];
            if (!NavMesh.SamplePosition(_target, out NavMeshHit onMesh, SampleRadius, NavMesh.AllAreas)) return;
            if (!NavMesh.CalculatePath(transform.position, onMesh.position, NavMesh.AllAreas, _path)) return;

            _cornerCount = _path.GetCornersNonAlloc(_corners);
            _cornerIndex = _cornerCount > 1 ? 1 : 0; // 0번은 지금 자리
        }

        private static float DistanceXZ(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return math.sqrt(dx * dx + dz * dz);
        }
    }
}
