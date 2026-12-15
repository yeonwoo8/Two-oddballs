using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>XZ 평면의 축 정렬 사각형 (월드 x → x, 월드 z → y).</summary>
    public readonly struct Aabb2
    {
        public readonly float2 Min;
        public readonly float2 Max;

        public Aabb2(float2 min, float2 max)
        {
            Min = math.min(min, max);
            Max = math.max(min, max);
        }
    }

    /// <summary>
    /// 에너지탄이 튕기는 장애물 목록. 씬에서 한 번 뽑아 만들고 시뮬레이션 동안 바뀌지 않는다.
    /// 탄의 반지름은 사각형을 그만큼 부풀려 처리한다 (탄 = 점, 장애물 = 부푼 사각형).
    /// 실행: 모두 (서버·클라가 같은 데이터로 같은 계산). 순수 C#, 할당 없음.
    /// </summary>
    public sealed class ObstacleField
    {
        /// <summary>장애물이 없는 빈 필드.</summary>
        public static readonly ObstacleField Empty = new ObstacleField(new Aabb2[0]);

        private readonly Aabb2[] _boxes;

        public ObstacleField(Aabb2[] boxes) => _boxes = boxes;

        public int Count => _boxes.Length;

        /// <summary>
        /// from → to 로 움직이는 점(반지름 radius)이 처음 닿는 장애물.
        /// t는 0~1 (이동 비율), normal은 닿은 면의 바깥 방향. 시작부터 안에 있으면 t = 0, normal = 0.
        /// </summary>
        public bool Sweep(float2 from, float2 to, float radius, out float t, out float2 normal)
        {
            t = float.MaxValue;
            normal = float2.zero;
            float2 delta = to - from;
            bool hit = false;

            for (int i = 0; i < _boxes.Length; i++)
            {
                float2 min = _boxes[i].Min - radius;
                float2 max = _boxes[i].Max + radius;

                if (math.all(from > min) && math.all(from < max))
                {
                    t = 0f;
                    normal = float2.zero;
                    return true; // 장애물 안에서 시작 (벽 속에 대고 쏨)
                }

                if (!SegmentVsBox(from, delta, min, max, out float boxT, out float2 boxNormal)) continue;
                if (boxT >= t) continue;
                t = boxT;
                normal = boxNormal;
                hit = true;
            }

            return hit;
        }

        /// <summary>가장 가까운 장애물까지 거리 (안이면 0, 장애물이 없으면 무한대).</summary>
        public float DistanceTo(float2 point)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < _boxes.Length; i++)
                best = math.min(best, math.distancesq(point, math.clamp(point, _boxes[i].Min, _boxes[i].Max)));
            return math.sqrt(best);
        }

        // 슬랩(slab) 방법: x 구간과 y 구간에 들어가는 시간의 겹침
        private static bool SegmentVsBox(float2 from, float2 delta, float2 min, float2 max, out float t, out float2 normal)
        {
            t = 0f;
            normal = float2.zero;
            float tEnter = 0f;
            float tExit = 1f;

            for (int axis = 0; axis < 2; axis++)
            {
                float d = delta[axis];
                float p = from[axis];
                if (math.abs(d) < 1e-8f)
                {
                    if (p <= min[axis] || p >= max[axis]) return false; // 평행하고 바깥
                    continue;
                }

                float inv = 1f / d;
                float t1 = (min[axis] - p) * inv;
                float t2 = (max[axis] - p) * inv;
                float sign = -1f;
                if (t1 > t2)
                {
                    (t1, t2) = (t2, t1);
                    sign = 1f;
                }

                if (t1 > tEnter)
                {
                    tEnter = t1;
                    normal = axis == 0 ? new float2(sign, 0f) : new float2(0f, sign);
                }
                tExit = math.min(tExit, t2);
                if (tEnter > tExit) return false;
            }

            if (math.all(normal == float2.zero)) return false; // 들어가는 면이 없음 (시작이 경계 위)
            t = tEnter;
            return true;
        }
    }
}
