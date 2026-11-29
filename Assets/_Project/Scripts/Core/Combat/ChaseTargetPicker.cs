using System.Collections.Generic;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터가 쫓을 대상 고르기: 후보(행성에 있는 플레이어) 중 수평 거리가 가장 가까운 쪽.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class ChaseTargetPicker
    {
        /// <summary>가장 가까운 후보의 번호. 후보가 없으면 -1.</summary>
        public static int PickNearest(float3 self, IReadOnlyList<float3> candidates)
        {
            int best = -1;
            float bestDistanceSq = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                float3 d = candidates[i] - self;
                float distanceSq = d.x * d.x + d.z * d.z;
                if (distanceSq >= bestDistanceSq) continue;
                bestDistanceSq = distanceSq;
                best = i;
            }
            return best;
        }
    }
}
