using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 행성 윗면의 모양. XZ 위치 → 땅 높이를 공식으로 구한다: 높이 0 평면 + 언덕(<see cref="TerrainShape"/>).
    /// 언덕이 없으면 평평한 땅. 언덕에 격자(<see cref="TerrainShape.Cell"/>)가 있으면 저폴리:
    /// 격자점(<see cref="LowPolyGrid"/>: 흔든 위치, 칸마다 섞인 대각선)에서만 언덕 높이를 재고 삼각형 평면으로 잇는다.
    /// 땅 메시(GroundChunks)도 같은 <see cref="LowPolyGrid"/>를 써서 공식과 메시가 정확히 같다.
    /// 모두 같은 공식을 쓰므로 높이는 동기화하지 않아도 되고, 판정은 지금처럼 XZ 평면에서 한다.
    /// 실행: 모두. 순수 C#.
    /// </summary>
    public readonly struct PlanetSurface
    {
        private const float SlopeStep = 0.05f; // 기복 법선을 재는 간격 (m)
        private const float MarchStep = 0.25f; // 커서 광선을 전진시키는 간격 (m)
        private const int MaxMarchSteps = 1024;
        private const int RefineSteps = 12;

        /// <summary>걸어 다니는 반경 (m, XZ). 이 밖은 가장자리 높이로 고정한다.</summary>
        public readonly float WalkRadius;

        /// <summary>언덕 (default = 없음).</summary>
        public readonly TerrainShape Relief;

        public PlanetSurface(float walkRadius, in TerrainShape relief = default)
        {
            WalkRadius = math.max(0f, walkRadius);
            Relief = relief;
        }

        /// <summary>언덕이 없는 평지.</summary>
        public bool IsFlat => !Relief.HasRelief;

        /// <summary>저폴리 땅인가 (격자가 있는 언덕).</summary>
        public bool IsLowPoly => Relief.Cell > 0f && !IsFlat;

        /// <summary>저폴리 삼각형 배치 (<see cref="IsLowPoly"/>일 때만 의미 있음).</summary>
        public LowPolyGrid Grid => new LowPolyGrid(Relief.Cell, Relief.Jitter, WalkRadius, math.hash(Relief.Offset));

        /// <summary>파이기 전 땅 높이 (가운데 = 0).</summary>
        public float HeightAt(float2 xz) => HeightAt(xz, null);

        /// <summary>
        /// 구덩이까지 반영한 땅 높이. 저폴리면 구덩이 깊이도 격자점에서만 빼고 삼각형으로 이어,
        /// 땅 메시(격자점 높이 − 깊이)와 정확히 같다.
        /// </summary>
        public float HeightAt(float2 xz, CraterField craters)
        {
            if (!IsLowPoly || math.lengthsq(xz) >= WalkRadius * WalkRadius)
                return SmoothHeightAt(xz) - (craters != null ? craters.DepthAt(xz) : 0f);

            LowPolyGrid grid = Grid;
            if (!grid.TryLocate(xz, out int2 i0, out int2 i1, out int2 i2, out float3 w))
                return SmoothHeightAt(xz) - (craters != null ? craters.DepthAt(xz) : 0f);
            return w.x * CornerHeight(grid.Vertex(i0), craters)
                 + w.y * CornerHeight(grid.Vertex(i1), craters)
                 + w.z * CornerHeight(grid.Vertex(i2), craters);
        }

        /// <summary>
        /// 물건이 덮는 사각형(XZ) 아래 땅의 평균 높이 (n×n 점). 배치물의 밑바닥을 여기에 맞추면
        /// 비탈에서 묻히는 쪽과 뜨는 쪽이 반반이 된다 (한 점이나 가장 낮은 점에 맞추면 한쪽만 크게 묻힌다).
        /// </summary>
        public float RestHeight(float2 min, float2 max, int samples = 5)
        {
            GroundUnder(min, max, samples, out float average, out _);
            return average;
        }

        /// <summary>사각형 아래 가장 낮은 땅 (n×n 점, 모서리 포함). 큰 장애물처럼 밑에 틈이 보이면 안 되는 물건용.</summary>
        public float LowestHeight(float2 min, float2 max, int samples = 5)
        {
            GroundUnder(min, max, samples, out _, out float lowest);
            return lowest;
        }

        private void GroundUnder(float2 min, float2 max, int samples, out float average, out float lowest)
        {
            int n = math.max(samples, 1);
            float sum = 0f;
            lowest = float.MaxValue;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    float2 t = n == 1 ? new float2(0.5f) : new float2(x, z) / (n - 1);
                    float h = HeightAt(math.lerp(min, max, t));
                    sum += h;
                    lowest = math.min(lowest, h);
                }
            average = sum / (n * n);
        }

        private float3 Point3(float2 xz) => new float3(xz.x, SmoothHeightAt(xz), xz.y);

        private float CornerHeight(float2 corner, CraterField craters) =>
            SmoothHeightAt(corner) - (craters != null ? craters.DepthAt(corner) : 0f);

        /// <summary>격자로 깎기 전의 매끈한 높이. 저폴리 격자점의 높이이기도 하다.</summary>
        public float SmoothHeightAt(float2 xz)
        {
            if (IsFlat) return 0f;
            float d = math.length(xz);
            if (d > WalkRadius && d > 0f)
            {
                xz *= WalkRadius / d;
                d = WalkRadius;
            }
            return Relief.HeightAt(xz, d, WalkRadius);
        }

        /// <summary>땅이 바라보는 방향 (단위 벡터). 소품을 경사에 맞춰 기울일 때 쓴다.</summary>
        public float3 NormalAt(float2 xz)
        {
            if (IsFlat) return new float3(0f, 1f, 0f);
            float d = math.length(xz);
            if (d > WalkRadius) xz *= WalkRadius / d;
            if (IsLowPoly)
            {
                // 저폴리: 그 점이 속한 삼각형의 면 방향 (삼각형 안에서는 어디나 같다)
                LowPolyGrid grid = Grid;
                if (d >= WalkRadius) xz *= (WalkRadius - 1e-3f) / math.max(d, 1e-3f);
                if (grid.TryLocate(xz, out int2 i0, out int2 i1, out int2 i2, out _))
                {
                    float3 a = Point3(grid.Vertex(i0)), b = Point3(grid.Vertex(i1)), c = Point3(grid.Vertex(i2));
                    float3 n = math.cross(b - a, c - a);
                    return math.normalize(n.y < 0f ? -n : n);
                }
            }
            // 노이즈는 식으로 미분하기 번거로워 양옆 높이 차이로 기울기를 잰다
            float dx = HeightAt(xz + new float2(SlopeStep, 0f)) - HeightAt(xz - new float2(SlopeStep, 0f));
            float dz = HeightAt(xz + new float2(0f, SlopeStep)) - HeightAt(xz - new float2(0f, SlopeStep));
            return math.normalize(new float3(-dx, 2f * SlopeStep, -dz));
        }

        /// <summary>
        /// 커서 광선이 가리키는 땅 위치.
        /// 언덕이 있으면 광선을 조금씩 전진시켜 처음 땅 밑으로 들어간 곳을 찾고, 그 사이를 반씩 좁혀 정확히 맞춘다
        /// (언덕 뒤에 가려진 곳이 아니라 앞 언덕에 맞는다). 평평하면 높이 0 평면.
        /// 하늘을 가리키거나 땅이 광선 뒤쪽이면 false.
        /// </summary>
        /// <param name="direction">단위 벡터.</param>
        public bool TryPoint(float3 origin, float3 direction, out float2 xz)
        {
            if (!IsFlat) return TryMarch(origin, direction, out xz);

            xz = float2.zero;
            if (direction.y > -1e-4f) return false;
            float t = -origin.y / direction.y;
            if (t <= 0f) return false;
            xz = (origin + direction * t).xz;
            return true;
        }

        /// <summary>
        /// 걷는 반경 안을 step 간격으로 훑어 가장 가파른 경사 (도). 언덕은 식으로 최댓값을 못 구해 표본으로 잰다.
        /// CharacterController의 Slope Limit보다 작아야 걸어 올라온다.
        /// 에디터·테스트용 (무겁다).
        /// </summary>
        public float SteepestSlopeDegrees(float step)
        {
            step = math.max(step, 0.05f);
            float steepest = 0f;
            for (float x = -WalkRadius; x <= WalkRadius; x += step)
                for (float z = -WalkRadius; z <= WalkRadius; z += step)
                {
                    var p = new float2(x, z);
                    if (math.lengthsq(p) > WalkRadius * WalkRadius) continue;
                    steepest = math.max(steepest, math.degrees(math.acos(math.saturate(NormalAt(p).y))));
                }
            return steepest;
        }

        private bool TryMarch(float3 origin, float3 direction, out float2 xz)
        {
            xz = float2.zero;
            if (direction.y > -1e-4f) return false; // 하늘을 가리킴

            // 땅이 있을 수 있는 높이 범위 [bottom, top] 안에서만 찾는다
            float top = Relief.Amplitude;
            float bottom = -Relief.Amplitude - Relief.EdgeDrop;
            float start = math.max(0f, (origin.y - top) / -direction.y);
            float end = (origin.y - bottom) / -direction.y;
            if (end <= 0f) return false; // 땅이 카메라 뒤

            float step = math.max(MarchStep, (end - start) / MaxMarchSteps);
            float above = start;
            for (float t = start + step; ; t += step)
            {
                bool last = t >= end;
                if (last) t = end;
                if (Below(origin, direction, t))
                {
                    float below = t;
                    for (int i = 0; i < RefineSteps; i++)
                    {
                        float mid = 0.5f * (above + below);
                        if (Below(origin, direction, mid)) below = mid; else above = mid;
                    }
                    xz = (origin + direction * below).xz;
                    return true;
                }
                above = t;
                if (last) break;
            }
            xz = (origin + direction * end).xz; // 바닥 높이 안에서 못 만남 (float 오차) → 가장 낮은 곳
            return true;
        }

        private bool Below(float3 origin, float3 direction, float t)
        {
            float3 p = origin + direction * t;
            return p.y <= HeightAt(p.xz);
        }
    }
}
