using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 탄이 맞힐 수 있는 표적들 (XZ 평면의 원). 몬스터는 움직이므로 프레임마다 다시 채운다 (배열 재사용, 할당 없음).
    /// 실행: 모두. 순수 C#.
    /// </summary>
    public sealed class TargetField
    {
        private readonly float2[] _centers;
        private readonly float[] _radii;

        public TargetField(int capacity)
        {
            _centers = new float2[capacity];
            _radii = new float[capacity];
        }

        public int Count { get; private set; }
        public int Capacity => _centers.Length;

        public void Clear() => Count = 0;

        /// <summary>표적 하나를 이번 프레임에서 뺀다 (번호는 그대로 유지). 죽은 몬스터에 탄이 막히지 않게.</summary>
        public void Disable(int index)
        {
            if (index >= 0 && index < Count) _radii[index] = -1f;
        }

        /// <summary>표적 하나 추가. 가득 차면 false. 번호는 추가한 순서 (0부터).</summary>
        public bool Add(float2 center, float radius)
        {
            if (Count >= _centers.Length) return false;
            _centers[Count] = center;
            _radii[Count] = radius;
            Count++;
            return true;
        }

        /// <summary>
        /// 선분 from→to를 지나는 반지름 <paramref name="radius"/>의 탄이 처음 닿는 표적.
        /// t는 선분 위 비율(0~1). 표적 안에서 시작하면 t = 0.
        /// </summary>
        public bool Sweep(float2 from, float2 to, float radius, out float t, out int index)
        {
            t = 1f;
            index = -1;
            float2 delta = to - from;
            float a = math.dot(delta, delta);

            for (int i = 0; i < Count; i++)
            {
                if (_radii[i] < 0f) continue; // 빠진 표적
                float r = _radii[i] + radius;
                float2 f = from - _centers[i];
                float c = math.dot(f, f) - r * r;
                if (c <= 0f)
                {
                    // 이미 겹쳐 있음
                    if (index < 0 || t > 0f) { t = 0f; index = i; }
                    continue;
                }
                if (a < 1e-12f) continue;

                float b = math.dot(f, delta);
                if (b >= 0f) continue; // 멀어지는 중
                float discriminant = b * b - a * c;
                if (discriminant < 0f) continue;

                float hitT = (-b - math.sqrt(discriminant)) / a;
                if (hitT < 0f || hitT > 1f) continue;
                if (index >= 0 && hitT >= t) continue; // 같은 거리면 먼저 넣은 표적
                t = hitT;
                index = i;
            }
            return index >= 0;
        }
    }
}
