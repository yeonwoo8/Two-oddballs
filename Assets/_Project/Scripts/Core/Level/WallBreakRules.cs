using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 벽에 박으면 겉조각이 어디서 몇 단 떨어지나. 기둥 하나의 상태는 숫자 하나(ulong):
    /// 줄마다 2비트 = 땅에서부터 떨어진 단 수 0~3 (32줄까지). 그래서 동기화가 가볍고, 늦게 들어온 사람도 이 숫자만 받으면 된다.
    /// 모양만 바뀌고 탄·몬스터 충돌(<c>ObstacleField</c>)은 그대로다 — 탄 궤적이 부서지는 순서에 의존하지 않게.
    /// 실행: 계산은 서버, 읽기는 모두. 순수 C#.
    /// </summary>
    public static class WallBreakRules
    {
        public const int MaxColumns = 32;
        public const int MaxRowsPerColumn = 3;

        /// <summary>그 줄에서 떨어진 단 수.</summary>
        public static int FallenRows(ulong state, int column) => (int)(state >> (column * 2)) & 3;

        /// <summary>그 줄의 그 단이 떨어졌나 (묻힌 단 포함).</summary>
        public static bool IsFallen(ulong state, WallLayout layout, int column, int row)
        {
            int fallen = FallenRows(state, column);
            return fallen > 0 && row < layout.BaseRow(column) + fallen;
        }

        /// <summary>
        /// from에 있는 것이 벽에 박음: 마주 본 면에서 가장 가까운 줄이 centerRows단, 같은 면의 양옆 줄이 sideRows단 더 떨어진다.
        /// 이미 최대로 떨어진 줄은 그대로.
        /// </summary>
        public static ulong Break(ulong state, WallLayout layout, float2 from, int centerRows, int sideRows)
        {
            int face = FaceToward(layout, from);
            int count = layout.ColumnsOn(face);
            float width = layout.ColumnWidth(face);
            float along = math.dot(from - layout.Center, WallLayout.Right(face)) + width * count * 0.5f;
            int hit = math.clamp((int)math.floor(along / width), 0, count - 1);

            int first = layout.FirstColumn(face);
            state = Drop(state, layout, first + hit, centerRows);
            if (hit > 0) state = Drop(state, layout, first + hit - 1, sideRows);
            if (hit < count - 1) state = Drop(state, layout, first + hit + 1, sideRows);
            return state;
        }

        /// <summary>기둥 상자까지 거리 (안이면 0).</summary>
        public static float Distance(WallLayout layout, float2 point) =>
            math.length(math.max(math.abs(point - layout.Center) - layout.Size.xz * 0.5f, 0f));

        // 상자 밖으로 가장 많이 나간 축의 면
        private static int FaceToward(WallLayout layout, float2 from)
        {
            float2 d = from - layout.Center;
            float2 outside = math.abs(d) - layout.Size.xz * 0.5f;
            if (outside.x > outside.y) return d.x >= 0f ? 1 : 3;
            return d.y >= 0f ? 0 : 2;
        }

        private static ulong Drop(ulong state, WallLayout layout, int column, int rows)
        {
            int next = math.min(FallenRows(state, column) + rows, layout.MaxFallen(column));
            return (state & ~(3UL << (column * 2))) | ((ulong)next << (column * 2));
        }
    }
}
