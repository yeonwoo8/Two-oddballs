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
        // 벽에서 미끄러질 때 경계에서 살짝 떨어져 다시 검사한다 (경계 위에서 쏘면 바로 막힘으로 나온다)
        private const float WallSkin = 0.01f;

        private Enemy _enemy;
        private EnemyAttack _attack;
        private EnemyCharge _charge; // 돌진하는 몬스터만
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
        private StuckState _stuck;

        /// <summary>측정용: 스폰 뒤 걸린 횟수 (모든 몬스터 합계는 <see cref="TotalStuckCount"/>).</summary>
        public int StuckCount { get; private set; }

        /// <summary>측정용: 이 서버에서 몬스터들이 걸린 횟수 합계 (고치기 전후 비교).</summary>
        public static int TotalStuckCount { get; private set; }

        /// <summary>측정용: 합계를 0으로.</summary>
        public static void ResetStuckStats() => TotalStuckCount = 0;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _attack = GetComponent<EnemyAttack>();
            _charge = GetComponent<EnemyCharge>();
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
            if ((_attack != null && _attack.IsWindingUp) || (_charge != null && _charge.IsBusy))
            {
                // 예고 중엔 제자리 (피할 틈, 젖히는 동작이 읽히게). 돌진·기절 중에는 EnemyCharge가 옮긴다. 일부러 멈춘 것이라 걸림 측정은 새로 시작
                Vector3 p = transform.position;
                StuckRules.Update(ref _stuck, new float2(p.x, p.z), Time.timeAsDouble, false, 0f, 0f);
                return;
            }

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
                // 다음 점에 닿았거나, 다다음 점이 직선으로 보이면 넘긴다 (모서리에 바짝 붙어 돌지 않게)
                while (_cornerIndex < _cornerCount - 1 &&
                       (DistanceXZ(position, _corners[_cornerIndex]) < CornerReachDistance
                        || CanWalkStraight(position, _corners[_cornerIndex + 1])))
                    _cornerIndex++;
                Vector3 corner = _cornerCount > 0 ? _corners[_cornerIndex] : _target;
                waypoint = new float2(corner.x, corner.z);
                distanceToTarget = DistanceXZ(position, _target);
            }

            float2 velocity = EnemySteering.Velocity(here, waypoint, distanceToTarget, _neighbors, _steering);
            bool wantsToMove = _hasTarget && distanceToTarget > _steering.StopDistance;
            if (StuckRules.Update(ref _stuck, here, Time.timeAsDouble, wantsToMove, _enemy.Data.StuckMinDistance, _enemy.Data.StuckWindow))
                RecoverFromStuck(here);
            if (math.lengthsq(velocity) < 1e-6f) return;

            Vector3 step = new Vector3(velocity.x, 0f, velocity.y) * Time.deltaTime;
            // NavMesh 밖(장애물 속, 행성 밖)으로 나가지 않게, 막히면 벽 따라 미끄러진다
            Vector3 next = MoveAlongNavMesh(position, step);
            transform.SetPositionAndRotation(next, Quaternion.LookRotation(step));
        }

        // 막히면 벽까지는 가고, 남은 이동은 벽과 나란히 (WallSlide). 미끄러진 길도 막히면(오목한 모서리 안쪽) 거기까지만
        private static Vector3 MoveAlongNavMesh(Vector3 from, Vector3 step)
        {
            Vector3 to = from + step;
            if (!NavMesh.Raycast(from, to, out NavMeshHit hit, NavMesh.AllAreas)) return to;

            float2 normal = math.normalizesafe(new float2(hit.normal.x, hit.normal.z));
            float2 rest = new float2(to.x - hit.position.x, to.z - hit.position.z);
            float2 slide = WallSlide.Project(rest, normal);
            Vector3 start = hit.position + new Vector3(normal.x, 0f, normal.y) * WallSkin;
            Vector3 slid = start + new Vector3(slide.x, 0f, slide.y);
            return NavMesh.Raycast(start, slid, out NavMeshHit hit2, NavMesh.AllAreas) ? hit2.position : slid;
        }

        // NavMesh 위에서 막힘없이 직선으로 갈 수 있나 (NavMesh는 몬스터 반지름만큼 벽에서 떨어져 구워져 있다)
        private static bool CanWalkStraight(Vector3 from, Vector3 to) => !NavMesh.Raycast(from, to, out _, NavMesh.AllAreas);

        // 걸림: 지금 꺾이는 점은 포기하고 다음 점으로, 다음 프레임에 경로를 다시 구한다
        private void RecoverFromStuck(float2 here)
        {
            StuckCount++;
            TotalStuckCount++;
            if (_cornerIndex < _cornerCount - 1) _cornerIndex++;
            _nextRepathTime = 0f;
#if UNITY_EDITOR
            Debug.Log($"[EnemyMover] {name} 걸림 {StuckCount}회 @ ({here.x:F1}, {here.y:F1})");
#endif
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
