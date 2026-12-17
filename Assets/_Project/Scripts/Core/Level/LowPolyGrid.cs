using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 저폴리 땅의 삼각형 배치. 땅 공식(<see cref="PlanetSurface"/>)과 땅 메시(GroundChunks, 굽기 도구)가 이 한 곳의 규칙을 같이 써서
    /// 보이는 면과 판정 높이가 정확히 같다.
    ///   격자점: (ix, iz) × Cell에서 시드로 정한 만큼 XZ를 흔든다(격자 티 없애기). 테두리 근처는 흔들지 않고, 행성 밖 점은 테두리 원 위로 당긴다.
    ///   대각선: 칸마다 해시로 "/" 또는 "\"를 골라 줄무늬를 없앤다.
    /// 실행: 모두. 순수 C#.
    /// </summary>
    public readonly struct LowPolyGrid
    {
        /// <summary>
        /// 흔들림 상한 (칸 크기 비율). 0.25 이상이면 한 점이 맞은편 대각선을 넘어 삼각형이 뒤집힐 수 있다
        /// (꼭짓점 합 2j &lt; 1 − 2j). 뒤집히면 땅에 구멍과 겹침이 생긴다.
        /// </summary>
        public const float MaxJitter = 0.24f;

        public readonly float Cell;
        public readonly float Jitter;
        public readonly float WalkRadius;
        private readonly uint _seed;

        /// <param name="jitter">격자점을 흔드는 정도 (칸 크기의 ±비율, 최대 <see cref="MaxJitter"/>).</param>
        public LowPolyGrid(float cell, float jitter, float walkRadius, uint seed)
        {
            Cell = math.max(cell, 1e-3f);
            Jitter = math.clamp(jitter, 0f, MaxJitter);
            WalkRadius = walkRadius;
            _seed = seed | 1u;
        }

        /// <summary>격자점 (ix, iz)의 실제 XZ 위치.</summary>
        public float2 Vertex(int2 index)
        {
            float2 p = (float2)index * Cell;
            float r = math.length(p);
            if (r > WalkRadius) return p * (WalkRadius / r); // 테두리를 둥글게
            if (r > WalkRadius - 1.5f * Cell || Jitter <= 0f) return p; // 테두리 근처는 그대로 (원이 찌그러지지 않게)
            uint h = math.hash(new int3(index, (int)_seed));
            var u = new float2(h & 0xFFFF, h >> 16) / 65535f; // 0~1 두 개
            return p + (u * 2f - 1f) * (Jitter * Cell);
        }

        /// <summary>칸 (ix, iz)의 두 삼각형 꼭짓점 번호. 위에서 볼 때 반시계(법선이 위).</summary>
        public void Triangles(int2 cell, out int2 a0, out int2 a1, out int2 a2, out int2 b0, out int2 b1, out int2 b2)
        {
            int2 a = cell, b = cell + new int2(1, 0), d = cell + new int2(0, 1), e = cell + 1;
            if ((math.hash(new int3(cell, (int)(_seed * 31u))) & 1u) == 0u)
            {
                // "/" : b–d 대각선
                a0 = a; a1 = d; a2 = b;
                b0 = b; b1 = d; b2 = e;
            }
            else
            {
                // "\" : a–e 대각선
                a0 = a; a1 = d; a2 = e;
                b0 = a; b1 = e; b2 = b;
            }
        }

        /// <summary>
        /// xz가 들어 있는 삼각형과 무게중심 좌표. 흔들린 점 때문에 이웃 칸의 삼각형일 수 있어 자기 칸부터 주변 8칸까지 본다.
        /// 못 찾으면 (행성 밖, 테두리의 납작한 삼각형) false.
        /// </summary>
        public bool TryLocate(float2 xz, out int2 v0, out int2 v1, out int2 v2, out float3 weights)
        {
            int2 home = (int2)math.floor(xz / Cell);
            if (TryCell(home, xz, out v0, out v1, out v2, out weights)) return true;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    if (TryCell(home + new int2(dx, dz), xz, out v0, out v1, out v2, out weights)) return true;
                }
            return false;
        }

        private bool TryCell(int2 cell, float2 xz, out int2 v0, out int2 v1, out int2 v2, out float3 weights)
        {
            Triangles(cell, out int2 a0, out int2 a1, out int2 a2, out int2 b0, out int2 b1, out int2 b2);
            if (Inside(a0, a1, a2, xz, out weights)) { v0 = a0; v1 = a1; v2 = a2; return true; }
            if (Inside(b0, b1, b2, xz, out weights)) { v0 = b0; v1 = b1; v2 = b2; return true; }
            v0 = v1 = v2 = default;
            return false;
        }

        private bool Inside(int2 i0, int2 i1, int2 i2, float2 p, out float3 weights)
        {
            float2 a = Vertex(i0), b = Vertex(i1), c = Vertex(i2);
            float2 ab = b - a, ac = c - a, ap = p - a;
            float area = ab.x * ac.y - ab.y * ac.x;
            weights = default;
            if (math.abs(area) < 1e-6f) return false; // 테두리에서 납작해진 삼각형
            float wb = (ap.x * ac.y - ap.y * ac.x) / area;
            float wc = (ab.x * ap.y - ab.y * ap.x) / area;
            float wa = 1f - wb - wc;
            const float eps = -1e-5f; // 모서리 위의 점이 양쪽 다 빠지지 않게
            if (wa < eps || wb < eps || wc < eps) return false;
            weights = new float3(wa, wb, wc);
            return true;
        }
    }
}
