using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 행성 윗면의 모양: 반지름이 큰 구의 윗부분(돔). XZ 위치 → 땅 높이를 공식으로 구한다.
    /// 정상(0,0)이 높이 0이고 가장자리로 갈수록 낮아진다. <see cref="CurvatureRadius"/>가 0이면 평평한 땅 (Y2 중앙 평지).
    /// 모두 같은 공식을 쓰므로 높이는 동기화하지 않아도 되고, 판정은 지금처럼 XZ 평면에서 한다.
    /// 실행: 모두. 순수 C#.
    /// </summary>
    public readonly struct PlanetSurface
    {
        /// <summary>구의 반지름 (m). 작을수록 둥글다. 0 = 평평.</summary>
        public readonly float CurvatureRadius;

        /// <summary>걸어 다니는 반경 (m, XZ). 이 밖은 가장자리 높이로 고정한다.</summary>
        public readonly float WalkRadius;

        public PlanetSurface(float curvatureRadius, float walkRadius)
        {
            WalkRadius = math.max(0f, walkRadius);
            // 구보다 넓게 걸을 수는 없다 (그 바깥엔 윗면이 없다)
            CurvatureRadius = curvatureRadius <= 0f ? 0f : math.max(curvatureRadius, WalkRadius);
        }

        public bool IsFlat => CurvatureRadius <= 0f;

        /// <summary>땅 높이 (정상 = 0, 바깥은 음수).</summary>
        public float HeightAt(float2 xz)
        {
            if (IsFlat) return 0f;
            float d = math.min(math.length(xz), WalkRadius);
            return math.sqrt(CurvatureRadius * CurvatureRadius - d * d) - CurvatureRadius;
        }

        /// <summary>땅이 바라보는 방향 (단위 벡터). 소품을 경사에 맞춰 기울일 때 쓴다.</summary>
        public float3 NormalAt(float2 xz)
        {
            if (IsFlat) return new float3(0f, 1f, 0f);
            float d = math.length(xz);
            if (d > WalkRadius) xz *= WalkRadius / d;
            float up = math.sqrt(math.max(0f, CurvatureRadius * CurvatureRadius - math.lengthsq(xz)));
            return math.normalize(new float3(xz.x, up, xz.y));
        }

        /// <summary>
        /// 커서 광선이 가리키는 땅 위치. 구에 닿으면 닿은 곳, 지평선 너머(하늘)를 가리키면 광선이 구에 가장 가까이 지나는 곳 —
        /// 지평선에서 두 값이 같아 커서가 하늘로 넘어가도 조준 방향이 튀지 않는다.
        /// 평평하면 높이 0 평면. 땅이 광선 뒤쪽이면 false.
        /// </summary>
        /// <param name="direction">단위 벡터.</param>
        public bool TryPoint(float3 origin, float3 direction, out float2 xz)
        {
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

        /// <summary>가장자리 경사 (도). CharacterController의 Slope Limit보다 작아야 걸어 올라온다.</summary>
        public float EdgeSlopeDegrees => IsFlat ? 0f : math.degrees(math.asin(WalkRadius / CurvatureRadius));
    }
}
