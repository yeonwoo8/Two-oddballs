using Game.Combat;
using Game.Core;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class BoltSimulationTests
    {
        private const float Eps = 1e-4f;
        private static readonly BoltParams Standard = new BoltParams(speed: 20f, maxBounces: 1, lifetimeTicks: 600, radius: 0f);

        // x = 10 에 세로로 긴 벽 (두께 1)
        private static ObstacleField WallAtX10() =>
            new ObstacleField(new[] { new Aabb2(new float2(10f, -50f), new float2(11f, 50f)) });

        private static void Run(ref BoltState bolt, in BoltParams p, ObstacleField field, int ticks)
        {
            for (int i = 0; i < ticks; i++) BoltSimulation.Step(ref bolt, p, field);
        }

        [Test]
        public void NoObstacles_MovesSpeedTimesTime()
        {
            var bolt = BoltState.Spawn(float2.zero, new float2(1, 0), Standard);
            Run(ref bolt, Standard, ObstacleField.Empty, CombatTick.Rate); // 1초

            Assert.AreEqual(20f, bolt.Position.x, Eps);
            Assert.AreEqual(0f, bolt.Position.y, Eps);
            Assert.IsTrue(bolt.Alive);
        }

        [Test]
        public void HitsWall_ReflectsOnlyThatAxis()
        {
            var bolt = BoltState.Spawn(new float2(5f, 0f), math.normalize(new float2(1, 1)), Standard);
            BoltStepEvents all = BoltStepEvents.None;
            for (int i = 0; i < 30; i++) all |= BoltSimulation.Step(ref bolt, Standard, WallAtX10());

            Assert.IsTrue((all & BoltStepEvents.Bounced) != 0);
            Assert.Less(bolt.Direction.x, 0f, "x는 반대로");
            Assert.Greater(bolt.Direction.y, 0f, "y는 그대로");
            Assert.AreEqual(math.abs(bolt.Direction.x), bolt.Direction.y, Eps, "입사각 = 반사각");
            Assert.Less(bolt.Position.x, 10f, "벽을 넘지 않음");
        }

        [Test]
        public void BouncePosition_IsExactlyAtWallSurface()
        {
            // 한 틱 이동량 20/60 ≈ 0.333. 벽 직전에서 시작해 한 틱 안에 맞고 되돌아온다
            var bolt = BoltState.Spawn(new float2(9.9f, 0f), new float2(1, 0), Standard);
            BoltSimulation.Step(ref bolt, Standard, WallAtX10());

            float traveled = 20f * CombatTick.Delta;
            float expected = 10f - (traveled - 0.1f); // 0.1 가서 벽, 나머지만큼 되돌아옴
            Assert.AreEqual(expected, bolt.Position.x, 1e-2f);
            Assert.AreEqual(-1f, bolt.Direction.x, Eps);
        }

        [Test]
        public void FastBolt_DoesNotTunnelThroughThinWall()
        {
            var fast = new BoltParams(speed: 600f, maxBounces: 1, lifetimeTicks: 600, radius: 0f); // 틱당 10m
            var thin = new ObstacleField(new[] { new Aabb2(new float2(5f, -5f), new float2(5.05f, 5f)) });
            var bolt = BoltState.Spawn(float2.zero, new float2(1, 0), fast);

            BoltSimulation.Step(ref bolt, fast, thin);

            Assert.Less(bolt.Position.x, 5f, "한 틱에 벽 너머로 넘어가면 안 됨");
        }

        [Test]
        public void Corner_TwoBouncesInOneTick()
        {
            // 오른쪽 벽과 위쪽 벽이 만나는 모서리로 대각선 발사, 튕김 2회 허용
            var p = new BoltParams(speed: 120f, maxBounces: 2, lifetimeTicks: 600, radius: 0f); // 틱당 2m
            var corner = new ObstacleField(new[]
            {
                new Aabb2(new float2(1f, -10f), new float2(2f, 10f)),   // x = 1 벽
                new Aabb2(new float2(-10f, 1f), new float2(10f, 2f)),   // y = 1 벽
            });
            var bolt = BoltState.Spawn(new float2(0.5f, 0.4f), math.normalize(new float2(1, 1)), p);

            BoltSimulation.Step(ref bolt, p, corner);

            Assert.AreEqual(0, bolt.BouncesLeft);
            Assert.Less(bolt.Direction.x, 0f);
            Assert.Less(bolt.Direction.y, 0f);
            Assert.Less(bolt.Position.x, 1f);
            Assert.Less(bolt.Position.y, 1f);
        }

        [Test]
        public void NoBouncesLeft_DiesOnObstacle()
        {
            var noBounce = new BoltParams(20f, maxBounces: 0, lifetimeTicks: 600, radius: 0f);
            var bolt = BoltState.Spawn(new float2(9.9f, 0f), new float2(1, 0), noBounce);

            BoltStepEvents e = BoltSimulation.Step(ref bolt, noBounce, WallAtX10());

            Assert.IsFalse(bolt.Alive);
            Assert.IsTrue((e & BoltStepEvents.HitObstacle) != 0);
        }

        [Test]
        public void SecondWallHit_AfterOneBounce_Dies()
        {
            // 두 벽 사이 복도: 1회 튕기고 반대편 벽에서 사라진다
            var corridor = new ObstacleField(new[]
            {
                new Aabb2(new float2(10f, -50f), new float2(11f, 50f)),
                new Aabb2(new float2(-11f, -50f), new float2(-10f, 50f)),
            });
            var bolt = BoltState.Spawn(float2.zero, new float2(1, 0), Standard);
            Run(ref bolt, Standard, corridor, 200);

            Assert.IsFalse(bolt.Alive);
            Assert.AreEqual(0, bolt.BouncesLeft);
        }

        [Test]
        public void Lifetime_Expires()
        {
            var shortLived = new BoltParams(20f, 1, lifetimeTicks: 10, radius: 0f);
            var bolt = BoltState.Spawn(float2.zero, new float2(1, 0), shortLived);
            BoltStepEvents last = BoltStepEvents.None;
            for (int i = 0; i < 10; i++) last = BoltSimulation.Step(ref bolt, shortLived, ObstacleField.Empty);

            Assert.IsFalse(bolt.Alive);
            Assert.IsTrue((last & BoltStepEvents.Expired) != 0);
        }

        [Test]
        public void SpawnInsideObstacle_DiesImmediately()
        {
            var bolt = BoltState.Spawn(new float2(10.5f, 0f), new float2(1, 0), Standard);
            BoltSimulation.Step(ref bolt, Standard, WallAtX10());
            Assert.IsFalse(bolt.Alive, "벽 속에 대고 쏜 탄은 바로 사라진다");
        }

        [Test]
        public void Radius_HitsEarlier()
        {
            var fat = new BoltParams(20f, maxBounces: 0, lifetimeTicks: 600, radius: 0.5f);
            var bolt = BoltState.Spawn(new float2(9f, 0f), new float2(1, 0), fat);
            Run(ref bolt, fat, WallAtX10(), 10);

            Assert.IsFalse(bolt.Alive);
            Assert.AreEqual(9.5f, bolt.Position.x, 1e-3f, "반지름 0.5면 중심이 9.5에서 닿는다");
        }

        [Test]
        public void SameInput_SameTrajectory_BitForBit()
        {
            var field = new ObstacleField(new[]
            {
                new Aabb2(new float2(10f, -50f), new float2(11f, 50f)),
                new Aabb2(new float2(-3f, 6f), new float2(4f, 7f)),
            });
            var p = new BoltParams(23.7f, 3, 400, 0.15f);
            var a = BoltState.Spawn(new float2(0.3f, -1.1f), new float2(0.83f, 0.41f), p);
            var b = BoltState.Spawn(new float2(0.3f, -1.1f), new float2(0.83f, 0.41f), p);

            for (int i = 0; i < 400; i++)
            {
                BoltSimulation.Step(ref a, p, field);
                BoltSimulation.Step(ref b, p, field);
                Assert.AreEqual(a.Position.x, b.Position.x, 0f, $"tick {i}");
                Assert.AreEqual(a.Position.y, b.Position.y, 0f, $"tick {i}");
                Assert.AreEqual(a.Alive, b.Alive, $"tick {i}");
            }
        }

        [Test]
        public void FrameRateIndependent_30vs144fps()
        {
            // 화면 프레임이 달라도 FixedTickClock이 같은 틱 수를 주면 결과가 같다
            var field = WallAtX10();
            var p = new BoltParams(17f, 1, 600, 0.1f);
            var at30 = BoltState.Spawn(float2.zero, math.normalize(new float2(1f, 0.3f)), p);
            var at144 = at30;
            var clock30 = new FixedTickClock(CombatTick.Rate);
            var clock144 = new FixedTickClock(CombatTick.Rate);

            for (int f = 0; f < 30 * 2; f++)
                for (int t = clock30.Advance(1.0 / 30); t > 0; t--) BoltSimulation.Step(ref at30, p, field);
            for (int f = 0; f < 144 * 2; f++)
                for (int t = clock144.Advance(1.0 / 144); t > 0; t--) BoltSimulation.Step(ref at144, p, field);

            Assert.AreEqual(clock30.CurrentTick, clock144.CurrentTick);
            Assert.AreEqual(at30.Position.x, at144.Position.x, 0f);
            Assert.AreEqual(at30.Position.y, at144.Position.y, 0f);
        }
    }
}
