using System;
using Unity.Mathematics;

namespace Game.Level
{
    /// <summary>
    /// 기둥 하나에 겉조각이 어떻게 붙는지: 네 면을 세로 줄(column)로, 줄을 단(row)으로 나눈다. 모서리는 따로(안 떨어짐).
    /// 면 번호 0 = +Z, 1 = +X, 2 = -Z, 3 = -X. 줄 번호는 면 순서대로 이어 붙인다.
    /// 기둥 밑동은 땅에 묻혀 있어 줄마다 "땅 위로 드러난 첫 단"이 다르다 → 떨어진 단은 거기부터 센다.
    /// 크기와 땅 공식만으로 정해져 모두 같은 배치를 얻는다. 실행: 모두. 순수 C#.
    /// </summary>
    public sealed class WallLayout
    {
        public const int Faces = 4;

        private const float BuriedShare = 0.7f; // 이보다 많이 묻힌 단은 안 보이는 것으로 친다

        public readonly float2 Center;
        public readonly float Bottom;
        public readonly float3 Size;
        /// <summary>겉조각 두께 = 떨어졌을 때 파이는 깊이.</summary>
        public readonly float Shell;
        public readonly int Rows;
        public readonly float RowHeight;

        private readonly int _countX, _countZ;
        private readonly int[] _baseRows;

        /// <param name="center">기둥 중심 (XZ).</param>
        /// <param name="bottom">기둥 밑면 높이.</param>
        /// <param name="pieceSize">겉조각 하나의 원래 폭·높이 (m). 여기 맞춰 개수를 정하고 남는 만큼 늘린다.</param>
        public WallLayout(float2 center, float bottom, float3 size, float shell, float pieceSize, in PlanetSurface surface)
        {
            if (size.x <= shell * 2f || size.z <= shell * 2f) throw new ArgumentException($"기둥이 겉조각 두께보다 얇음: {size}");
            Center = center;
            Bottom = bottom;
            Size = size;
            Shell = shell;
            Rows = CountFor(size.y, pieceSize);
            RowHeight = size.y / Rows;
            _countX = CountFor(size.x - shell * 2f, pieceSize);
            _countZ = CountFor(size.z - shell * 2f, pieceSize);
            if (ColumnCount > WallBreakRules.MaxColumns) throw new ArgumentException($"줄이 {ColumnCount}개 (최대 {WallBreakRules.MaxColumns}): {size}");

            _baseRows = new int[ColumnCount];
            for (int i = 0; i < _baseRows.Length; i++)
            {
                float ground = surface.HeightAt(FacePoint(i)) - bottom;
                _baseRows[i] = math.clamp((int)math.floor(ground / RowHeight + 1f - BuriedShare), 0, Rows - 1);
            }
        }

        public int ColumnCount => 2 * (_countX + _countZ);

        public int ColumnsOn(int face) => face % 2 == 0 ? _countX : _countZ;
        public int FirstColumn(int face) => face / 2 * (_countX + _countZ) + (face % 2) * _countX;

        public int FaceOf(int column)
        {
            int face = Faces - 1;
            while (column < FirstColumn(face)) face--;
            return face;
        }

        /// <summary>면이 바라보는 방향 (XZ).</summary>
        public static float2 Normal(int face) => face switch
        {
            0 => new float2(0f, 1f),
            1 => new float2(1f, 0f),
            2 => new float2(0f, -1f),
            _ => new float2(-1f, 0f),
        };

        /// <summary>모델의 오른쪽(+X)이 향하는 방향 (조각을 Y축으로 face × 90° 돌려 붙인다).</summary>
        public static float2 Right(int face)
        {
            float2 n = Normal(face);
            return new float2(n.y, -n.x);
        }

        /// <summary>줄 하나의 폭 (m).</summary>
        public float ColumnWidth(int face) => Run(face) / ColumnsOn(face);

        /// <summary>그 줄 가운데가 면 위 어디인가 (XZ, 바깥 면).</summary>
        public float2 FacePoint(int column)
        {
            int face = FaceOf(column);
            float along = ((column - FirstColumn(face) + 0.5f) / ColumnsOn(face) - 0.5f) * Run(face);
            return Center + Normal(face) * HalfDepth(face) + Right(face) * along;
        }

        /// <summary>땅 위로 드러난 첫 단. 떨어진 단은 여기부터 센다 (그 아래는 묻혀 있다).</summary>
        public int BaseRow(int column) => _baseRows[column];

        /// <summary>이 줄에서 떨어질 수 있는 최대 단 수 (1 이상). 낮은 벽은 윗단까지 떨어져 귀퉁이가 깨진 모양이 된다 (심은 늘 남는다).</summary>
        public int MaxFallen(int column) => math.min(Rows - _baseRows[column], WallBreakRules.MaxRowsPerColumn);

        /// <summary>기둥 중심에서 그 면까지.</summary>
        public float HalfDepth(int face) => (face % 2 == 0 ? Size.z : Size.x) * 0.5f;

        private float Run(int face) => (face % 2 == 0 ? Size.x : Size.z) - Shell * 2f;

        private static int CountFor(float length, float pieceSize) => math.max(1, (int)math.round(length / pieceSize));
    }
}
