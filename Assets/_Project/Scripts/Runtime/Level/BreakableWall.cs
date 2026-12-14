using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace Game.Level
{
    /// <summary>
    /// 부서지는 기둥 하나의 겉모습. 장애물 상자(BoxCollider = 탄·몬스터 충돌)는 그대로 두고, 보이는 메시만 벽 키트로 조립한다.
    /// 어디가 떨어졌는지는 <see cref="WallDamage"/>가 동기화한 숫자로 받고, 바뀔 때만 이 벽 하나를 다시 만든다.
    /// 조각 고르기와 돌조각 배치는 벽·줄 번호로 정한 난수라 두 화면이 같은 모양이다.
    /// 편집 화면에서는 상자로 보인다 (플레이할 때 조립).
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(BoxCollider), typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class BreakableWall : MonoBehaviour
    {
        // 벽을 고칠 때만 쓰는 공용 작업 버퍼 (메인 스레드)
        private static readonly MeshCombiner _combiner = new MeshCombiner();

        private WallKit _kit;
        private PlanetSurface _surface;
        private int _index;
        private Mesh _mesh;

        public WallLayout Layout { get; private set; }

        /// <summary>지금 그려진 상태 (<see cref="WallBreakRules"/>).</summary>
        public ulong Shown { get; private set; }

        /// <summary>배치를 정하고 멀쩡한 벽을 만든다 (씬이 열릴 때 한 번).</summary>
        public void Init(int index, WallKit kit, in PlanetSurface surface)
        {
            _index = index;
            _kit = kit;
            _surface = surface;
            var box = GetComponent<BoxCollider>();
            Vector3 size = Vector3.Scale(transform.lossyScale, box.size);
            Vector3 center = transform.TransformPoint(box.center);
            Layout = new WallLayout(new float2(center.x, center.z), center.y - size.y * 0.5f, size, kit.Shell, kit.PieceSize, surface);
            _mesh = new Mesh { name = name + "_Wall" };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            GetComponent<MeshRenderer>().sharedMaterial = kit.Material;
            Show(0);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>그 상태의 모양으로 다시 만든다.</summary>
        public void Show(ulong state)
        {
            Shown = state;
            _combiner.Begin(transform);
            AddBody();
            for (int c = 0; c < Layout.ColumnCount; c++) AddColumn(state, c);
            _combiner.Write(_mesh);
        }

        /// <summary>겉조각 한 칸의 가운데 (월드, 바깥 면). 파편이 튀어나오는 자리.</summary>
        public Vector3 PieceCenter(int column, int row)
        {
            float2 p = Layout.FacePoint(column);
            return new Vector3(p.x, Layout.Bottom + (row + 0.5f) * Layout.RowHeight, p.y);
        }

        // 안 떨어지는 부분: 심, 윗면 덮개, 모서리
        private void AddBody()
        {
            float3 size = Layout.Size;
            float shell = Layout.Shell;
            var bottom = new Vector3(Layout.Center.x, Layout.Bottom, Layout.Center.y);
            float coreHeight = size.y - _kit.CapHeight;
            _combiner.Add(_kit.Core, bottom, Quaternion.identity, new Vector3(size.x - shell * 2f, coreHeight, size.z - shell * 2f));
            _combiner.Add(_kit.Cap, bottom + Vector3.up * coreHeight, Quaternion.identity, new Vector3(size.x - shell * 2f, 1f, size.z - shell * 2f));

            for (int face = 0; face < WallLayout.Faces; face++)
            {
                // 면의 오른쪽 끝 모서리 (모델은 +X +Z가 바깥)
                float halfWidth = Layout.HalfDepth((face + 1) % WallLayout.Faces);
                float2 at = Layout.Center + WallLayout.Normal(face) * (Layout.HalfDepth(face) - shell * 0.5f) + WallLayout.Right(face) * (halfWidth - shell * 0.5f);
                for (int row = 0; row < Layout.Rows; row++)
                {
                    Random rng = Rng(WallBreakRules.MaxColumns + face, row);
                    _combiner.Add(_kit.Corners[rng.NextInt(_kit.Corners.Count)], new Vector3(at.x, Layout.Bottom + row * Layout.RowHeight, at.y),
                        FaceRotation(face), new Vector3(1f, Layout.RowHeight, 1f));
                }
            }
        }

        private void AddColumn(ulong state, int column)
        {
            int face = Layout.FaceOf(column);
            float width = Layout.ColumnWidth(face);
            float height = Layout.RowHeight;
            Quaternion rotation = FaceRotation(face);
            float2 back = Layout.FacePoint(column) - WallLayout.Normal(face) * Layout.Shell;

            for (int row = 0; row < Layout.Rows; row++)
            {
                Random rng = Rng(column, row);
                var at = new Vector3(back.x, Layout.Bottom + row * height, back.y);
                if (!WallBreakRules.IsFallen(state, Layout, column, row))
                {
                    // 위아래로 뒤집은 것도 섞어 세 모델이 여섯처럼 보이게
                    bool flip = rng.NextBool();
                    _combiner.Add(_kit.Pieces[rng.NextInt(_kit.Pieces.Count)], flip ? at + Vector3.up * height : at,
                        flip ? rotation * Quaternion.Euler(0f, 0f, 180f) : rotation, new Vector3(width, height, 1f));
                    continue;
                }
                if (row >= Layout.BaseRow(column)) AddBrokenEdges(state, column, row, at, rotation, width, ref rng);
            }
            if (WallBreakRules.FallenRows(state, column) > 0) AddRubble(column, back, rotation, width);
        }

        // 남은 이웃과 맞닿는 변에 돌조각을 박아 반듯한 네모 구멍(문처럼 보임)이 되지 않게
        private void AddBrokenEdges(ulong state, int column, int row, Vector3 at, Quaternion rotation, float width, ref Random rng)
        {
            float height = Layout.RowHeight;
            bool top = row + 1 < Layout.Rows && !WallBreakRules.IsFallen(state, Layout, column, row + 1);
            bool left = !IsFallenBeside(state, column, -1, row);
            bool right = !IsFallenBeside(state, column, +1, row);
            for (int k = 0; k < _kit.ChunksPerEdge; k++)
            {
                float along = (k + rng.NextFloat(0.2f, 0.8f)) / _kit.ChunksPerEdge;
                if (top) AddChunk(at + rotation * new Vector3((along - 0.5f) * width, height, ChunkDepth(ref rng)), ref rng);
                if (left) AddChunk(at + rotation * new Vector3(-width * 0.5f, along * height, ChunkDepth(ref rng)), ref rng);
                if (right) AddChunk(at + rotation * new Vector3(width * 0.5f, along * height, ChunkDepth(ref rng)), ref rng);
            }
        }

        // 벽 밑에 쌓인 잔해
        private void AddRubble(int column, float2 back, Quaternion rotation, float width)
        {
            Random rng = Rng(column, WallBreakRules.MaxColumns);
            for (int k = 0; k < _kit.RubblePerColumn; k++)
            {
                float out01 = rng.NextFloat();
                Vector3 p = new Vector3(back.x, 0f, back.y) + rotation * new Vector3(rng.NextFloat(-0.6f, 0.6f) * width, 0f, 0.15f + 0.9f * out01 * out01);
                p.y = _surface.HeightAt(new float2(p.x, p.z)) + 0.05f;
                AddChunk(p, ref rng);
            }
        }

        private void AddChunk(Vector3 position, ref Random rng) =>
            _combiner.Add(_kit.Chunks[rng.NextInt(_kit.Chunks.Count)], position, rng.NextQuaternionRotation(),
                Vector3.one * rng.NextFloat(_kit.ChunkScale.x, _kit.ChunkScale.y));

        private float ChunkDepth(ref Random rng) => Layout.Shell * rng.NextFloat(0.3f, 0.6f);

        // 같은 면의 옆줄. 면 끝이면 모서리 기둥이 있으므로 안 떨어진 것
        private bool IsFallenBeside(ulong state, int column, int step, int row)
        {
            int beside = column + step;
            return beside >= 0 && beside < Layout.ColumnCount && Layout.FaceOf(beside) == Layout.FaceOf(column)
                && WallBreakRules.IsFallen(state, Layout, beside, row);
        }

        private Random Rng(int column, int row) => new Random(math.hash(new int3(_index, column, row)) | 1u);

        private static Quaternion FaceRotation(int face) => Quaternion.Euler(0f, face * 90f, 0f);
    }
}
