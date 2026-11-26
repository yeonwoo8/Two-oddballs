using System.Collections.Generic;
using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 비어 있는 스폰/착륙 지점 고르기. 이미 누가 서 있는 지점은 피한다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class SpawnPointPicker
    {
        /// <summary>
        /// minDistance 안에 아무도 없는 첫 지점의 인덱스. 전부 차 있으면 occupants 수로 돌려 가며 고른다.
        /// 지점이 없으면 -1.
        /// </summary>
        public static int PickIndex(IReadOnlyList<float3> points, IReadOnlyList<float3> occupants, float minDistance)
        {
            if (points == null || points.Count == 0) return -1;

            float minDistanceSq = minDistance * minDistance;
            for (int i = 0; i < points.Count; i++)
            {
                bool occupied = false;
                for (int j = 0; j < occupants.Count; j++)
                {
                    if (math.distancesq(points[i], occupants[j]) < minDistanceSq)
                    {
                        occupied = true;
                        break;
                    }
                }

                if (!occupied) return i;
            }

            return occupants.Count % points.Count;
        }
    }
}
