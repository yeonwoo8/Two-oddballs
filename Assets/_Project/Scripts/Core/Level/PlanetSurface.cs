using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 행성 윗면의 모양. XZ 위치 → 땅 높이를 공식으로 구한다.
    /// 돔(반지름이 큰 구의 윗부분, <see cref="CurvatureRadius"/>)과 언덕(<see cref="TerrainShape"/>)을 더한 높이다.
    /// 둘 다 없으면 평평한 땅 (Y2 중앙 평지). 돔은 언덕으로 옮겨 가는 중이라 곧 빠진다.
    /// 모두 같은 공식을 쓰므로 높이는 동기화하지 않아도 되고, 판정은 지금처럼 XZ 평면에서 한다.
    /// 실행: 모두. 순수 C#.
    /// </summary>
    public readonly struct PlanetSurface
    {
        private const float SlopeStep = 0.05f; // 기복 법선을 재는 간격 (m)
        private const float MarchStep = 0.25f; // 커서 광선을 전진시키는 간격 (m)
        private const int MaxMarchSteps = 1024;
        private const int RefineSteps = 12;

        /// <summary>구의 반지름 (m). 작을수록 둥글다. 0 = 돔 없음.</summary>
        public readonly float CurvatureRadius;

        /// <summary>걸어 다니는 반경 (m, XZ). 이 밖은 가장자리 높이로 고정한다.</summary>
        public readonly float WalkRadius;

        /// <summary>언덕 (default = 없음).</summary>
        public readonly TerrainShape Relief;

        public PlanetSurface(float curvatureRadius, float walkRadius, in TerrainShape relief = default)
        {
            WalkRadius = math.max(0f, walkRadius);
            // 구보다 넓게 걸을 수는 없다 (그 바깥엔 윗면이 없다)
            CurvatureRadius = curvatureRadius <= 0f ? 0f : math.max(curvatureRadius, WalkRadius);
            Relief = relief;
        }

        /// <summary>돔도 언덕도 없는 평지.</summary>
        public bool IsFlat => CurvatureRadius <= 0f && !Relief.HasRelief;

        /// <summary>땅 높이 (가운데 = 0).</summary>
        public float HeightAt(float2 xz)
        {
            float d = math.length(xz);
            if (d > WalkRadius && d > 0f)
            {
                xz *= WalkRadius / d;
                d = WalkRadius;
            }
            float h = DomeHeight(d);
            if (Relief.HasRelief) h += Relief.HeightAt(xz, d, WalkRadius);
            return h;
        }

        /// <summary>땅이 바라보는 방향 (단위 벡터). 소품을 경사에 맞춰 기울일 때 쓴다.</summary>
        public float3 NormalAt(float2 xz)
        {
            if (IsFlat) return new float3(0f, 1f, 0f);
            float d = math.length(xz);
            if (d > WalkRadius) xz *= WalkRadius / d;
            if (Relief.HasRelief)
            {
                // 노이즈는 식으로 미분하기 번거로워 양옆 높이 차이로 기울기를 잰다
                float dx = HeightAt(xz + new float2(SlopeStep, 0f)) - HeightAt(xz - new float2(SlopeStep, 0f));
                float dz = HeightAt(xz + new float2(0f, SlopeStep)) - HeightAt(xz - new float2(0f, SlopeStep));
                return math.normalize(new float3(-dx, 2f * SlopeStep, -dz));
            }
            float up = math.sqrt(math.max(0f, CurvatureRadius * CurvatureRadius - math.lengthsq(xz)));
            return math.normalize(new float3(xz.x, up, xz.y));
        }

        /// <summary>
        /// 커서 광선이 가리키는 땅 위치.
        /// 언덕이 있으면 광선을 조금씩 전진시켜 처음 땅 밑으로 들어간 곳을 찾고, 그 사이를 반씩 좁혀 정확히 맞춘다
        /// (언덕 뒤에 가려진 곳이 아니라 앞 언덕에 맞는다).
        /// 돔만 있으면 구와 만나는 곳, 지평선 너머(하늘)를 가리키면 광선이 구에 가장 가까이 지나는 곳 —
        /// 지평선에서 두 값이 같아 커서가 하늘로 넘어가도 조준 방향이 튀지 않는다.
        /// 평평하면 높이 0 평면. 땅이 광선 뒤쪽이면 false.
        /// </summary>
        /// <param name="direction">단위 벡터.</param>
        public bool TryPoint(float3 origin, float3 direction, out float2 xz)
        {
            if (Relief.HasRelief) return TryMarch(origin, direction, out xz);

            xz = float2.zero;
            float t;
            if (IsFlat)
            {
                if (direction.y > -1e-4f) return false;
                t = -origin.y / direction.y;
            }
            else
            {
                float3 toCenter = new float3(0f, -CurvatureRadius, 0f) - origin;
                float closest = math.dot(toCenter, direction);
                float missSq = math.lengthsq(toCenter) - closest * closest;
                float halfChordSq = CurvatureRadius * CurvatureRadius - missSq;
                t = halfChordSq > 0f ? closest - math.sqrt(halfChordSq) : closest;
            }
            if (t <= 0f) return false;
            xz = (origin + direction * t).xz;
            return true;
        }

        /// <summary>가장자리 경사 (도, 돔만). CharacterController의 Slope Limit보다 작아야 걸어 올라온다.</summary>
        public float EdgeSlopeDegrees => CurvatureRadius <= 0f ? 0f : math.degrees(math.asin(WalkRadius / CurvatureRadius));

        /// <summary>
        /// 걷는 반경 안을 step 간격으로 훑어 가장 가파른 경사 (도). 언덕은 식으로 최댓값을 못 구해 표본으로 잰다.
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

        private float DomeHeight(float distance) =>
            CurvatureRadius <= 0f ? 0f : math.sqrt(CurvatureRadius * CurvatureRadius - distance * distance) - CurvatureRadius;

        private bool TryMarch(float3 origin, float3 direction, out float2 xz)
        {
            xz = float2.zero;
            if (direction.y > -1e-4f) return false; // 하늘을 가리킴 (쿼터뷰에선 안 생긴다)

            // 땅이 있을 수 있는 높이 범위 [bottom, top] 안에서만 찾는다
            float top = Relief.Amplitude;
            float bottom = DomeHeight(WalkRadius) - Relief.Amplitude - Relief.EdgeDrop;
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
