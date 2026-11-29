using System.Collections.Generic;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>합체 구체의 단계.</summary>
    public enum FusionOrbPhase : byte
    {
        Forming,   // 두 탄이 교차점으로 날아오는 중
        Ready,     // 합체 완료: 누구든 좌클릭하면 발사
        Expired,   // 아무도 안 쏴서 사라짐
        Launched,  // 유도 중
    }

    /// <summary>
    /// 합체 구체 규칙: 언제 합체되고 언제 사라지는지, 누구를 쫓는지, 어떻게 꺾는지.
    /// 합체까지(두 탄이 날아오는 구간)는 시각만으로 정해진다(결정적). 유도 구간은 적 위치에 의존해 서버가 돌린다.
    /// 실행: 서버(판정·유도), 모두(단계 표시). 순수 C#.
    /// </summary>
    public static class FusionOrbRules
    {
        /// <summary>두 탄이 교차점에 모두 도착하는 시각 (더 먼 쪽 기준).</summary>
        public static double FormedAt(double firedAt, float2 originA, float2 originB, float2 point, float boltSpeed)
        {
            float farthest = math.max(math.distance(originA, point), math.distance(originB, point));
            return firedAt + farthest / boltSpeed;
        }

        public static FusionOrbPhase PhaseAt(double now, double formedAt, double expiresAt, bool launched)
        {
            if (launched) return FusionOrbPhase.Launched;
            if (now < formedAt) return FusionOrbPhase.Forming;
            return now < expiresAt ? FusionOrbPhase.Ready : FusionOrbPhase.Expired;
        }

        /// <summary>구체에서 가장 가까운 표적 번호 (탐색 반경 안). 없으면 -1.</summary>
        public static int PickNearest(float2 from, IReadOnlyList<float2> targets, float searchRadius)
        {
            int best = -1;
            float bestSq = searchRadius * searchRadius;
            for (int i = 0; i < targets.Count; i++)
            {
                float d = math.distancesq(from, targets[i]);
                if (d > bestSq) continue;
                bestSq = d;
                best = i;
            }
            return best;
        }

        /// <summary>
        /// 유도 한 걸음: 방향을 목표 쪽으로 최대 turnRate·dt만큼 돌린 뒤 speed·dt만큼 간다.
        /// 목표가 없으면 직진. 회전 제한 덕에 급히 꺾지 못하고 곡선을 그린다.
        /// </summary>
        public static void HomingStep(ref float2 position, ref float2 direction, bool hasTarget, float2 target,
            float speed, float turnRateDegrees, float dt)
        {
            if (hasTarget)
            {
                float2 toTarget = target - position;
                if (math.lengthsq(toTarget) > 1e-8f)
                {
                    float current = math.atan2(direction.y, direction.x);
                    float wanted = math.atan2(toTarget.y, toTarget.x);
                    float delta = wanted - current;
                    delta = math.atan2(math.sin(delta), math.cos(delta)); // -π~π, 짧은 쪽
                    float maxTurn = math.radians(turnRateDegrees) * dt;
                    float angle = current + math.clamp(delta, -maxTurn, maxTurn);
                    direction = new float2(math.cos(angle), math.sin(angle));
                }
            }
            position += direction * speed * dt;
        }
    }
}
