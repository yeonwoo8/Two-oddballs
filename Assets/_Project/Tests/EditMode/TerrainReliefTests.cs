using Game.Combat;
using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class TerrainReliefTests
    {
        private const float Walk = 45f;
        private const float Amp = 1.5f;
        private const float EdgeWidth = 5f;
        private const float EdgeDrop = 1f;

        private static PlanetSurface Hills(int seed = 1, float flatCenter = 0f) =>
            new PlanetSurface(Walk, new TerrainShape(Amp, 18f, seed, flatCenter, 6f, EdgeWidth, EdgeDrop));

        private static float3 Toward(float3 from, float3 to) => math.normalize(to - from);

        [Test]
        public void NoRelief_IsFlat()
        {
            Assert.IsTrue(new PlanetSurface(Walk).IsFlat);
            Assert.IsFalse(Hills().IsFlat);
        }

        [Test]
        public void SameSeed_SameGround_OtherSeed_Differs()
        {
            PlanetSurface a = Hills(7), b = Hills(7), c = Hills(8);
            float diff = 0f;
            for (int i = 0; i < 50; i++)
            {
                var p = new float2(i * 0.7f - 17f, i * -0.5f + 11f);
                Assert.AreEqual(a.HeightAt(p), b.HeightAt(p));
                diff = math.max(diff, math.abs(a.HeightAt(p) - c.HeightAt(p)));
            }
            Assert.Greater(diff, 0.1f);
        }

        [Test]
        public void Hills_StayWithinAmplitude_AndAreNotFlat()
        {
            PlanetSurface s = Hills();
            float lowest = 0f, highest = 0f;
            for (float x = -38f; x <= 38f; x += 1f)
                for (float z = -38f; z <= 38f; z += 1f)
                {
                    var p = new float2(x, z);
                    if (math.length(p) > Walk - EdgeWidth) continue; // 가장자리 밖은 따로
                    float h = s.HeightAt(p);
                    lowest = math.min(lowest, h);
                    highest = math.max(highest, h);
                }
            Assert.LessOrEqual(highest, Amp + 1e-3f);
            Assert.GreaterOrEqual(lowest, -Amp - 1e-3f);
            Assert.Greater(highest - lowest, Amp, "언덕이 거의 없음");
        }

        [Test]
        public void FlatCenter_IsLevel_ThenHillsAppear()
        {
            PlanetSurface s = Hills(flatCenter: 8f);
            for (int deg = 0; deg < 360; deg += 30)
            {
                math.sincos(math.radians(deg), out float sin, out float cos);
                Assert.AreEqual(0f, s.HeightAt(new float2(cos, sin) * 7.9f), 1e-5f, $"{deg}°");
            }
            float outside = 0f;
            for (int deg = 0; deg < 360; deg += 10)
            {
                math.sincos(math.radians(deg), out float sin, out float cos);
                outside = math.max(outside, math.abs(s.HeightAt(new float2(cos, sin) * 20f)));
            }
            Assert.Greater(outside, 0.2f);
        }

        [Test]
        public void FlatCenter_CanSitOffCenter()
        {
            // Y1: 착륙 지점(우주선 자리)이 행성 가운데가 아니다
            var spot = new float2(0f, -27f);
            var s = new PlanetSurface(Walk, new TerrainShape(Amp, 18f, 1, 10f, 6f, EdgeWidth, EdgeDrop, spot));
            for (int deg = 0; deg < 360; deg += 30)
            {
                math.sincos(math.radians(deg), out float sin, out float cos);
                Assert.AreEqual(0f, s.HeightAt(spot + new float2(cos, sin) * 9.9f), 1e-5f, $"{deg}°");
            }
        }

        [Test]
        public void Edge_DropsSmoothly_AndStaysBeyond()
        {
            PlanetSurface s = Hills();
            for (int deg = 0; deg < 360; deg += 45)
            {
                math.sincos(math.radians(deg), out float sin, out float cos);
                var dir = new float2(cos, sin);
                Assert.AreEqual(-EdgeDrop, s.HeightAt(dir * Walk), 1e-4f, $"{deg}° 끝");
                Assert.AreEqual(-EdgeDrop, s.HeightAt(dir * 200f), 1e-4f, $"{deg}° 바깥");
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SteepestSlope_IsWalkable(int seed)
        {
            // 플레이어 CharacterController Slope Limit 45°, 여유 5°. 가장자리는 언덕이 사라지는 경사와 내려가는 경사가 더해진다
            Assert.Less(Hills(seed).SteepestSlopeDegrees(0.5f), 40f);
        }

        [Test]
        public void Normal_MatchesSlopeOfHeight()
        {
            PlanetSurface s = Hills();
            var p = new float2(12f, -9f);
            const float h = 0.05f;
            float dx = (s.HeightAt(p + new float2(h, 0f)) - s.HeightAt(p - new float2(h, 0f))) / (2f * h);
            float dz = (s.HeightAt(p + new float2(0f, h)) - s.HeightAt(p - new float2(0f, h))) / (2f * h);
            Assert.Less(math.distance(math.normalize(new float3(-dx, 1f, -dz)), s.NormalAt(p)), 1e-3f);
        }

        [Test]
        public void CursorRay_HitsGroundPointItAimsAt()
        {
            // 쿼터뷰 카메라처럼 위·뒤에서 내려다본다. 가려지지 않은 땅이면 그 점에 맞아야 한다
            PlanetSurface s = Hills();
            var camera = new float3(0f, 16f, -14f);
            int checkedPoints = 0;
            for (float x = -15f; x <= 15f; x += 2.5f)
                for (float z = -6f; z <= 20f; z += 2.5f)
                {
                    var ground = new float2(x, z);
                    var target = new float3(ground.x, s.HeightAt(ground), ground.y);
                    Assert.IsTrue(s.TryPoint(camera, Toward(camera, target), out float2 xz));
                    float3 hit = new float3(xz.x, s.HeightAt(xz), xz.y);
                    // 앞 언덕에 가려졌으면 그 언덕에 맞는 게 맞다: 맞은 점은 늘 목표보다 카메라 쪽
                    Assert.LessOrEqual(math.distance(camera, hit), math.distance(camera, target) + 0.1f);
                    if (math.distance(ground, xz) < 0.1f) checkedPoints++;
                }
            Assert.Greater(checkedPoints, 100, "대부분의 땅은 가려지지 않으므로 정확히 맞아야 함");
        }

        [Test]
        public void CursorRay_SmallMove_SmallChange_OnOpenGround()
        {
            PlanetSurface s = Hills(flatCenter: 10f);
            var camera = new float3(0f, 16f, -14f);
            float2 previous = default;
            float largest = 0f;
            for (int i = 0; i <= 200; i++)
            {
                var target = new float3(-5f + i * 0.05f, 0f, 3f); // 평지 위를 커서가 옆으로 지나감
                Assert.IsTrue(s.TryPoint(camera, Toward(camera, target), out float2 xz));
                if (i > 0) largest = math.max(largest, math.distance(previous, xz));
                previous = xz;
            }
            Assert.Less(largest, 0.1f);
        }

        [Test]
        public void CursorRay_GroundBehindCamera_OrSky_IsFalse()
        {
            PlanetSurface s = Hills();
            Assert.IsFalse(s.TryPoint(new float3(0f, -288f, -10f), Toward(new float3(0f, -288f, -10f), new float3(0f, -300f, 0f)), out _));
            Assert.IsFalse(s.TryPoint(new float3(0f, 16f, -14f), new float3(0f, 0f, 1f), out _));
        }

        // ---- 저폴리 (격자 1.5m) ----

        private const float Cell = 1.5f;

        private static PlanetSurface LowPoly(int seed = 1, float flatCenter = 0f) =>
            new PlanetSurface(Walk, new TerrainShape(Amp, 18f, seed, flatCenter, 6f, EdgeWidth, EdgeDrop, default, Cell, 0.2f));

        [Test]
        public void LowPoly_Bump_StaysOutOfFlatArea()
        {
            // 착륙 지점처럼 평지로 둔 곳은 잔 울퉁불퉁함도 없다 (평지 끝에서 격자 두 칸 안쪽까지)
            PlanetSurface s = LowPoly(flatCenter: 10f);
            for (float x = -7f; x <= 7f; x += 0.37f)
                for (float z = -7f; z <= 7f; z += 0.37f)
                    if (x * x + z * z <= 49f) Assert.AreEqual(0f, s.HeightAt(new float2(x, z)), 1e-5f);
        }

        [Test]
        public void LowPoly_Craters_AreCutAtGridPoints()
        {
            // 구덩이도 격자점에서만 빼고 삼각형으로 잇는다 = 땅 메시와 같은 모양
            PlanetSurface s = LowPoly();
            var craters = new CraterField(s, new ObstacleField(new Aabb2[0]), new KeepFlat[0], 1.5f);
            craters.Add(new Crater { Center = new float2(4f, 4f), Radius = 3f, Depth = 0.7f });
            var corner = new float2(3f, 4.5f); // 격자점 (1.5의 배수)
            Assert.AreEqual(s.SmoothHeightAt(corner) - craters.DepthAt(corner), s.HeightAt(corner, craters), 1e-4f);
            var inside = new float2(3.4f, 4.7f);
            Assert.Less(s.HeightAt(inside, craters), s.HeightAt(inside) - 0.1f, "파인 곳은 낮다");
        }

        [Test]
        public void LowPoly_GridPoints_KeepSmoothHeight()
        {
            PlanetSurface s = LowPoly();
            for (int x = -20; x <= 20; x += 3)
                for (int z = -20; z <= 20; z += 3)
                {
                    var p = new float2(x, z) * Cell;
                    Assert.AreEqual(s.SmoothHeightAt(p), s.HeightAt(p), 1e-4f, $"{p}");
                }
        }

        [Test]
        public void LowPoly_EachTriangle_IsFlat()
        {
            // 한 삼각형 안의 여러 점: 법선이 같고, 높이가 그 평면 위에 있다
            PlanetSurface s = LowPoly();
            for (int k = 0; k < 40; k++)
            {
                var corner = new float2(k % 8 - 4, k / 8 - 2) * Cell;
                foreach (bool upper in new[] { false, true })
                {
                    float2 p1 = corner + (upper ? new float2(0.8f, 0.7f) : new float2(0.2f, 0.1f)) * Cell;
                    float2 p2 = corner + (upper ? new float2(0.6f, 0.9f) : new float2(0.1f, 0.6f)) * Cell;
                    float3 n = s.NormalAt(p1);
                    Assert.Less(math.distance(n, s.NormalAt(p2)), 1e-4f, $"{corner} {(upper ? "위" : "아래")} 삼각형");
                    // 평면: p2 높이 = p1 높이 − (법선 xz · 이동) / 법선 y
                    float expected = s.HeightAt(p1) - math.dot(n.xz, p2 - p1) / n.y;
                    Assert.AreEqual(expected, s.HeightAt(p2), 1e-3f);
                }
            }
        }

        [Test]
        public void LowPoly_NoSeamsBetweenTriangles()
        {
            // 칸 경계·대각선을 지나도 높이가 끊기지 않는다
            PlanetSurface s = LowPoly();
            float largest = 0f;
            for (float x = -10f; x < 10f; x += 0.01f)
            {
                var p = new float2(x, 3.3f);
                largest = math.max(largest, math.abs(s.HeightAt(p + new float2(0.01f, 0f)) - s.HeightAt(p)));
            }
            Assert.Less(largest, 0.01f);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void LowPoly_SteepestSlope_IsWalkable(int seed) =>
            Assert.Less(LowPoly(seed).SteepestSlopeDegrees(0.5f), 40f);

        [Test]
        public void LowPoly_CursorRay_HitsGroundPointItAimsAt()
        {
            PlanetSurface s = LowPoly();
            var camera = new float3(0f, 16f, -14f);
            int exact = 0;
            for (float x = -15f; x <= 15f; x += 2.5f)
                for (float z = -6f; z <= 20f; z += 2.5f)
                {
                    var ground = new float2(x, z);
                    var target = new float3(ground.x, s.HeightAt(ground), ground.y);
                    Assert.IsTrue(s.TryPoint(camera, Toward(camera, target), out float2 xz));
                    if (math.distance(ground, xz) < 0.1f) exact++;
                }
            Assert.Greater(exact, 100);
        }
    }
}
