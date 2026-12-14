using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class WallBreakRulesTests
    {
        private static readonly PlanetSurface Flat = new PlanetSurface(0f, 30f);

        private static WallLayout Wall(float x, float y, float z, float bottom = 0f) =>
            new WallLayout(float2.zero, bottom, new float3(x, y, z), 0.4f, 1f, Flat);

        [TestCase(3f, 3f, 2, 2)]
        [TestCase(3f, 8f, 2, 7)]
        [TestCase(6f, 2f, 5, 1)]
        public void Layout_SplitsFacesIntoColumns(float x, float z, int onX, int onZ)
        {
            WallLayout wall = Wall(x, 3f, z);
            Assert.AreEqual(onX, wall.ColumnsOn(0));
            Assert.AreEqual(onZ, wall.ColumnsOn(1));
            Assert.AreEqual(2 * (onX + onZ), wall.ColumnCount);
            Assert.LessOrEqual(wall.ColumnCount, WallBreakRules.MaxColumns);
        }

        [Test]
        public void Layout_EveryColumnIsOnItsFace()
        {
            WallLayout wall = Wall(4f, 4f, 6f);
            for (int c = 0; c < wall.ColumnCount; c++)
            {
                int face = wall.FaceOf(c);
                Assert.That(c, Is.InRange(wall.FirstColumn(face), wall.FirstColumn(face) + wall.ColumnsOn(face) - 1));
                Assert.AreEqual(wall.HalfDepth(face), math.dot(wall.FacePoint(c), WallLayout.Normal(face)), 1e-4f);
            }
        }

        [Test]
        public void Hit_DropsNearestColumnMost_AndNeighboursLess()
        {
            WallLayout wall = Wall(8f, 4f, 3f);
            ulong state = WallBreakRules.Break(0, wall, new float2(0f, 2.5f), 2, 1);
            int first = wall.FirstColumn(0);
            int[] fallen = new int[wall.ColumnsOn(0)];
            for (int i = 0; i < fallen.Length; i++) fallen[i] = WallBreakRules.FallenRows(state, first + i);
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 2, 1, 0, 0 }, fallen);
            for (int c = first + fallen.Length; c < wall.ColumnCount; c++) Assert.AreEqual(0, WallBreakRules.FallenRows(state, c), "다른 면은 그대로");
        }

        [TestCase(0f, 5f, 0)]
        [TestCase(5f, 0f, 1)]
        [TestCase(0f, -5f, 2)]
        [TestCase(-5f, 0f, 3)]
        public void Hit_BreaksTheFaceItCameFrom(float x, float z, int face)
        {
            WallLayout wall = Wall(3f, 3f, 3f);
            ulong state = WallBreakRules.Break(0, wall, new float2(x, z), 2, 1);
            Assert.AreNotEqual(0UL, state);
            for (int c = 0; c < wall.ColumnCount; c++)
                if (WallBreakRules.FallenRows(state, c) > 0) Assert.AreEqual(face, wall.FaceOf(c));
        }

        [Test]
        public void Hit_ColumnIsTheOneInFrontOfTheHitter()
        {
            // 면마다 오른쪽 방향이 달라 좌우가 뒤집히기 쉽다 → 떨어진 줄이 실제로 가장 가까운지 거리로 확인
            WallLayout wall = Wall(6f, 3f, 8f);
            foreach (float2 from in new[] { new float2(2f, 5f), new float2(4f, 3f), new float2(-2f, -5f), new float2(-4f, 3f), new float2(4f, -3.2f) })
            {
                ulong state = WallBreakRules.Break(0, wall, from, 2, 1);
                int nearest = 0, most = 0;
                for (int c = 1; c < wall.ColumnCount; c++)
                {
                    if (math.distance(wall.FacePoint(c), from) < math.distance(wall.FacePoint(nearest), from)) nearest = c;
                    if (WallBreakRules.FallenRows(state, c) > WallBreakRules.FallenRows(state, most)) most = c;
                }
                Assert.AreEqual(nearest, most, $"{from}에서 박음");
            }
        }

        [Test]
        public void RepeatedHits_StopAtTheLimit()
        {
            foreach (float height in new[] { 1.8f, 2.4f, 4.4f })
            {
                WallLayout wall = Wall(3f, height, 3f);
                var from = new float2(0.2f, 3f);
                ulong state = 0;
                for (int i = 0; i < 10; i++) state = WallBreakRules.Break(state, wall, from, 2, 1);
                for (int c = 0; c < wall.ColumnCount; c++)
                    Assert.LessOrEqual(WallBreakRules.FallenRows(state, c), wall.MaxFallen(c), $"높이 {height} 줄 {c}");
                Assert.AreEqual(state, WallBreakRules.Break(state, wall, from, 2, 1), "다 떨어졌으면 더 바뀌지 않음");
            }
        }

        [Test]
        public void AlmostBuriedWall_StillBreaks()
        {
            // 오르막 쪽은 윗단만 보일 만큼 묻힌다. 박았는데 아무 일도 없으면 안 된다
            WallLayout wall = Wall(3f, 2f, 3f, bottom: -1.9f);
            for (int c = 0; c < wall.ColumnCount; c++) Assert.AreEqual(1, wall.MaxFallen(c));
            Assert.AreNotEqual(0UL, WallBreakRules.Break(0, wall, new float2(0f, 3f), 2, 1));
        }

        [Test]
        public void BuriedWall_CountsFromTheGround()
        {
            WallLayout wall = Wall(3f, 4f, 3f, bottom: -1f); // 아래 1m가 묻힘
            Assert.AreEqual(1, wall.BaseRow(0));
            ulong state = WallBreakRules.Break(0, wall, new float2(-0.5f, 3f), 1, 0);
            int column = wall.FirstColumn(0) + 0;
            Assert.IsTrue(WallBreakRules.IsFallen(state, wall, column, 1) || WallBreakRules.IsFallen(state, wall, column + 1, 1), "땅 위 첫 단이 떨어짐");
            Assert.IsFalse(WallBreakRules.IsFallen(state, wall, column, 2) || WallBreakRules.IsFallen(state, wall, column + 1, 2));
        }

        [Test]
        public void LastColumn_FitsInTheState()
        {
            WallLayout wall = Wall(8f, 4f, 8f); // 28줄
            float2 from = wall.FacePoint(wall.ColumnCount - 1) * 1.2f;
            from.y = wall.FacePoint(wall.ColumnCount - 1).y;
            ulong state = WallBreakRules.Break(0, wall, from, 3, 0);
            Assert.AreEqual(3, WallBreakRules.FallenRows(state, wall.ColumnCount - 1));
        }

        [Test]
        public void Distance_IsZeroInside_AndToTheSideOutside()
        {
            WallLayout wall = Wall(4f, 3f, 2f);
            Assert.AreEqual(0f, WallBreakRules.Distance(wall, float2.zero));
            Assert.AreEqual(1f, WallBreakRules.Distance(wall, new float2(3f, 0f)), 1e-4f);
        }
    }
}
