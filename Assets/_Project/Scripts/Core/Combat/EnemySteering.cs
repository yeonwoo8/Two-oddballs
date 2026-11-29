using System.Collections.Generic;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>몬스터 조향 수치 (EnemyData에서 만든다).</summary>
    public readonly struct SteeringParams
    {
        public readonly float Speed;
        /// <summary>대상과 이 거리 안이면 멈춘다 (몸이 겹치지 않게).</summary>
        public readonly float StopDistance;
        /// <summary>이 거리 안의 다른 몬스터에게서 밀려난다.</summary>
        public readonly float SeparationRadius;
        /// <summary>밀어내기 세기 (속도 배율, 가까울수록 커짐).</summary>
        public readonly float SeparationWeight;

        public SteeringParams(float speed, float stopDistance, float separationRadius, float separationWeight)
        {
            Speed = speed;
            StopDistance = stopDistance;
            SeparationRadius = separationRadius;
            SeparationWeight = separationWeight;
        }
    }

    /// <summary>
    /// 몬스터 이동 속도 계산 (XZ). 경로는 NavMesh가 주고(다음 꺾이는 점), 속도는 여기서 정한다:
    /// 다음 점 쪽으로 + 다른 몬스터에게서 밀려나기. 넉백·저속 같은 효과는 나중에 여기에 더한다.
    /// 실행: 서버. 순수 C#, 할당 없음.
    /// </summary>
    public static class EnemySteering
    {
        /// <param name="position">내 위치</param>
        /// <param name="waypoint">경로의 다음 점</param>
        /// <param name="distanceToTarget">쫓는 대상까지 남은 거리 (경로 길이가 아니라 직선이면 충분)</param>
        /// <param name="neighbors">다른 몬스터 위치 (나 자신이 섞여 있어도 된다: 거리 0은 무시)</param>
        public static float2 Velocity(float2 position, float2 waypoint, float distanceToTarget,
            IReadOnlyList<float2> neighbors, in SteeringParams p)
        {
            float2 seek = float2.zero;
            if (distanceToTarget > p.StopDistance)
            {
                float2 toWaypoint = waypoint - position;
                if (math.lengthsq(toWaypoint) > 1e-6f) seek = math.normalize(toWaypoint);
            }

            float2 push = float2.zero;
            float radiusSq = p.SeparationRadius * p.SeparationRadius;
            for (int i = 0; i < neighbors.Count; i++)
            {
                float2 away = position - neighbors[i];
                float distanceSq = math.lengthsq(away);
                if (distanceSq < 1e-6f || distanceSq >= radiusSq) continue; // 나 자신, 또는 멀리 있음
                float distance = math.sqrt(distanceSq);
                push += away / distance * (1f - distance / p.SeparationRadius); // 가까울수록 세게
            }

            float2 direction = seek + push * p.SeparationWeight;
            float length = math.length(direction);
            if (length < 1e-4f) return float2.zero;
            // 밀어내기가 더해져도 최고 속도는 넘지 않는다
            return direction / math.max(length, 1f) * p.Speed;
        }
    }
}
