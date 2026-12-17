using System;
using Game.Combat;
using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>땅에 파인 구덩이 하나. 이 값만 동기화하면 모두 같은 땅이 된다.</summary>
    public struct Crater
    {
        public float2 Center;
        public float Radius;
        public float Depth;
    }

    /// <summary>파지 않고 남겨 두는 원 (광맥, 우주선 자리).</summary>
    public readonly struct KeepFlat
    {
        public readonly float2 Center;
        public readonly float Radius;

        public KeepFlat(float2 center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    /// <summary>
    /// 이 행성에 파인 구덩이들. 땅 높이 = <see cref="PlanetSurface"/> − <see cref="DepthAt"/>.
    /// 겹친 구덩이는 더하지 않고 깊은 쪽을 쓴다 (같은 데를 여러 번 맞아도 끝없이 깊어지지 않게).
    /// 벽·광맥·우주선·행성 가장자리 쪽은 깊이가 0으로 줄어 물건이 떠 보이지 않는다.
    /// 높이만 바꾸고 판정(XZ 평면)은 그대로다 → 탄 궤적과 명중은 파인 순서에 의존하지 않는다.
    /// 실행: 모두 (같은 목록이면 같은 땅). 순수 C#, 읽을 때 할당 없음.
    /// </summary>
    public sealed class CraterField
    {
        private readonly PlanetSurface _surface;
        private readonly ObstacleField _obstacles;
        private readonly KeepFlat[] _keepFlat;
        private readonly float _fade;
        private Crater[] _craters = new Crater[16];

        /// <param name="fade">벽·지킬 곳·가장자리에서 이 거리(m)에 걸쳐 온전한 깊이가 된다.</param>
        public CraterField(in PlanetSurface surface, ObstacleField obstacles, KeepFlat[] keepFlat, float fade)
        {
            _surface = surface;
            _obstacles = obstacles;
            _keepFlat = keepFlat;
            _fade = math.max(fade, 1e-3f);
        }

        public int Count { get; private set; }

        public void Add(in Crater crater)
        {
            if (Count == _craters.Length) Array.Resize(ref _craters, Count * 2);
            _craters[Count++] = crater;
        }

        /// <summary>그 자리가 파인 깊이 (m, 0 이상). 탄·몬스터가 매 프레임 부르므로 벡터 함수 대신 풀어 쓴다.</summary>
        public float DepthAt(float2 xz)
        {
            float depth = 0f, x = xz.x, z = xz.y;
            for (int i = 0; i < Count; i++)
            {
                ref readonly Crater c = ref _craters[i];
                float dx = x - c.Center.x, dz = z - c.Center.y;
                float k = 1f - (dx * dx + dz * dz) / (c.Radius * c.Radius); // 가운데가 깊고 테두리가 땅과 매끄럽게 이어지는 그릇
                if (k <= 0f) continue;
                float d = c.Depth * k * k;
                if (d > depth) depth = d;
            }
            return depth > 0f ? depth * OpenShare(xz) : 0f; // 대부분의 자리는 구덩이 밖이라 여기서 끝난다
        }

        /// <summary>그 자리를 얼마나 팔 수 있나 (0 = 벽·광맥 등 지킬 곳, 1 = 트인 땅).</summary>
        public float OpenShare(float2 xz)
        {
            float clear = math.min(_fade, _surface.WalkRadius - math.length(xz));
            clear = math.min(clear, _obstacles.DistanceTo(xz));
            for (int i = 0; i < _keepFlat.Length && clear > 0f; i++)
                clear = math.min(clear, math.distance(xz, _keepFlat[i].Center) - _keepFlat[i].Radius);
            return math.saturate(clear / _fade);
        }
    }

    /// <summary>
    /// 새 구덩이를 파도 되는지, 얼마나 깊게 팔지. 실행: 서버. 순수 C#.
    /// </summary>
    public static class CraterRules
    {
        // 그릇 모양에서 가장 가파른 곳의 기울기 = 이 값 × 깊이 / 반지름 ((1-x²)²의 미분 최댓값)
        private const float SteepestSlope = 1.5396f;

        /// <summary>
        /// 행성 경사와 합쳐도 걸어 나올 수 있게 깊이를 줄인다. 가운데가 지킬 곳이거나 남는 깊이가 minDepth보다 얕으면 false.
        /// </summary>
        /// <param name="maxSlopeDegrees">땅 경사 + 구덩이 경사의 한계. CharacterController의 Slope Limit보다 작게.</param>
        public static bool TryPlan(float2 center, float radius, float depth, float minDepth, float maxSlopeDegrees,
            in PlanetSurface surface, CraterField field, out Crater crater)
        {
            crater = default;
            // 언덕이라 어디가 가장 가파른지 몰라 가운데와 둘레 8곳을 잰다
            float groundSlope = SlopeAt(surface, center);
            for (int i = 0; i < 8; i++)
            {
                math.sincos(i * math.PI / 4f, out float sin, out float cos);
                groundSlope = math.max(groundSlope, SlopeAt(surface, center + new float2(cos, sin) * radius));
            }
            float allowed = math.tan(math.radians(maxSlopeDegrees)) - groundSlope;
            float fitted = math.min(depth, allowed * radius / SteepestSlope);
            if (fitted * field.OpenShare(center) < minDepth) return false;
            crater = new Crater { Center = center, Radius = radius, Depth = fitted };
            return true;
        }

        private static float SlopeAt(in PlanetSurface surface, float2 xz)
        {
            float3 normal = surface.NormalAt(xz);
            return math.length(normal.xz) / normal.y;
        }
    }
}
