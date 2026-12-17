using Game.Combat;
using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class CraterFieldTests
    {
        // 가장자리 10 m에 걸쳐 4 m 내려가는 땅 (언덕 없이 경사만 있어 결과가 일정하다)
        private static readonly PlanetSurface Ground = new PlanetSurface(30f, new TerrainShape(0f, 0f, 0, edgeWidth: 10f, edgeDrop: 4f));
        private static readonly Crater Standard = new Crater { Center = new float2(5f, 5f), Radius = 3f, Depth = 0.7f };

        private static CraterField Field(Aabb2[] boxes = null, KeepFlat[] keep = null) =>
            new CraterField(Ground, new ObstacleField(boxes ?? new Aabb2[0]), keep ?? new KeepFlat[0], 1.5f);

        [Test]
        public void Bowl_IsDeepestInTheMiddle_AndMeetsTheGroundAtTheRim()
        {
            CraterField f = Field();
            f.Add(Standard);
            Assert.AreEqual(0.7f, f.DepthAt(Standard.Center), 1e-4f);
            float last = float.MaxValue;
            for (float r = 0f; r <= 3f; r += 0.25f)
            {
                float d = f.DepthAt(Standard.Center + new float2(r, 0f));
                Assert.LessOrEqual(d, last);
                last = d;
            }
            Assert.AreEqual(0f, f.DepthAt(Standard.Center + new float2(3f, 0f)), 1e-4f);
            Assert.AreEqual(0f, f.DepthAt(Standard.Center + new float2(4f, 0f)));
        }

        [Test]
        public void SamePlaceTwice_DoesNotGetDeeper()
        {
            CraterField f = Field();
            f.Add(Standard);
            f.Add(Standard);
            Assert.AreEqual(0.7f, f.DepthAt(Standard.Center), 1e-4f);
        }

        [Test]
        public void OrderOfCraters_DoesNotMatter()
        {
            var other = new Crater { Center = new float2(7f, 4f), Radius = 3f, Depth = 0.5f };
            CraterField a = Field(), b = Field();
            a.Add(Standard); a.Add(other);
            b.Add(other); b.Add(Standard);
            for (float x = 0f; x < 12f; x += 0.7f)
                Assert.AreEqual(a.DepthAt(new float2(x, 4.5f)), b.DepthAt(new float2(x, 4.5f)));
        }

        [Test]
        public void WallVeinAndEdge_StayFlat()
        {
            var wall = new Aabb2(new float2(6f, 3f), new float2(9f, 7f));
            var vein = new KeepFlat(new float2(3f, 5f), 1f);
            CraterField f = Field(new[] { wall }, new[] { vein });
            f.Add(Standard);
            Assert.AreEqual(0f, f.DepthAt(new float2(6f, 5f)), 1e-4f, "벽 밑동");
            Assert.AreEqual(0f, f.DepthAt(new float2(3.9f, 5f)), 1e-4f, "광맥 자리");

            CraterField edge = Field();
            edge.Add(new Crater { Center = new float2(28.5f, 0f), Radius = 3f, Depth = 0.7f });
            Assert.AreEqual(0f, edge.DepthAt(new float2(30f, 0f)), 1e-4f, "행성 가장자리");
        }

        [TestCase(0f)]
        [TestCase(10f)]
        [TestCase(20f)]
        [TestCase(25f)]
        public void PlannedCrater_CanBeWalkedOutOf(float distance)
        {
            CraterField f = Field();
            Assert.IsTrue(CraterRules.TryPlan(new float2(distance, 0f), 3f, 0.7f, 0.15f, 40f, Ground, f, out Crater c));
            f.Add(c);
            const float h = 0.05f;
            for (float x = distance - 3.2f; x < distance + 3.2f && x < 28f; x += 0.1f)
            {
                float slope = math.abs(Height(f, x + h) - Height(f, x - h)) / (2f * h);
                Assert.Less(math.degrees(math.atan(slope)), 40.5f, $"x {x}");
            }
        }

        private static float Height(CraterField f, float x) => Ground.HeightAt(new float2(x, 0f)) - f.DepthAt(new float2(x, 0f));

        [Test]
        public void NearTheEdge_IsShallower_ThanOnTop()
        {
            CraterField f = Field();
            CraterRules.TryPlan(float2.zero, 3f, 0.7f, 0.15f, 40f, Ground, f, out Crater top);
            CraterRules.TryPlan(new float2(24f, 0f), 3f, 0.7f, 0.15f, 40f, Ground, f, out Crater edge);
            Assert.AreEqual(0.7f, top.Depth, 1e-4f);
            Assert.Less(edge.Depth, top.Depth);
        }

        [Test]
        public void InsideWallOrOnVein_IsNotDug()
        {
            CraterField f = Field(new[] { new Aabb2(new float2(-1f), new float2(1f)) }, new[] { new KeepFlat(new float2(10f, 0f), 1.3f) });
            Assert.IsFalse(CraterRules.TryPlan(float2.zero, 3f, 0.7f, 0.15f, 40f, Ground, f, out _));
            Assert.IsFalse(CraterRules.TryPlan(new float2(10f, 0f), 3f, 0.7f, 0.15f, 40f, Ground, f, out _));
        }

        [Test]
        public void ObstacleDistance()
        {
            var field = new ObstacleField(new[] { new Aabb2(new float2(0f), new float2(2f)) });
            Assert.AreEqual(0f, field.DistanceTo(new float2(1f, 1f)));
            Assert.AreEqual(5f, field.DistanceTo(new float2(5f, 6f)), 1e-4f);
            Assert.IsTrue(float.IsPositiveInfinity(ObstacleField.Empty.DistanceTo(float2.zero)));
        }

        [Test]
        public void Shot_FromOutside_CrossesCraterLevel()
        {
            CraterField f = Field();
            f.Add(Standard);
            var muzzle = new float2(0f, 5f);
            var path = new ShotPath(muzzle, 0.5f, f.DepthAt(muzzle), 6f);
            for (float x = 0f; x <= 20f; x += 0.25f)
                Assert.AreEqual(0.5f, path.HeightAt(new float2(x, 5f)), 1e-5f);
        }

        [Test]
        public void Shot_FromInside_StartsAtMuzzle_RisesWithoutTouchingTheGround()
        {
            CraterField f = Field();
            f.Add(Standard);
            for (float start = -3f; start <= 3f; start += 0.5f)
            {
                float2 muzzle = Standard.Center + new float2(start, 0f);
                var path = new ShotPath(muzzle, 0.5f, f.DepthAt(muzzle), 6f);
                Assert.AreEqual(0.5f, path.HeightAt(muzzle) + f.DepthAt(muzzle), 1e-4f, "총구는 바닥에서 0.5m");
                for (float d = 0f; d <= 10f; d += 0.1f)
                {
                    float2 p = muzzle + new float2(d, 0f);
                    Assert.Greater(path.HeightAt(p) + f.DepthAt(p), 0.2f, $"총구 {start}, {d:F1}m에서 땅에 닿음");
                }
                Assert.AreEqual(0.5f, path.HeightAt(muzzle + new float2(6f, 0f)), 1e-4f);
            }
        }
    }
}
