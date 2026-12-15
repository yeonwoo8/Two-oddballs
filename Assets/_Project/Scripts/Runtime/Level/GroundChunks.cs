using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 파일 수 있는 땅. 구워 둔 땅 메시는 통째로 고치면 무거우므로, 게임이 시작되면 네모 조각(청크)으로 나눈 메시로 바꿔 끼우고
    /// 구덩이가 생기면 걸친 조각만 다시 만든다 (보이는 메시 + 걷는 충돌). 높이 공식은 <see cref="PlanetGround.GroundHeight"/>와 같다.
    /// 격자점이 행성 밖이면 테두리 원 위로 당겨 붙여 가장자리를 둥글게 맞춘다. 길찾기(NavMesh)는 다시 굽지 않는다 — 길은 XZ로만 쓰고 높이는 땅 공식.
    /// 실행: 모두, 로컬. 고칠 조각이 있을 때만 LateUpdate.
    /// </summary>
    [RequireComponent(typeof(PlanetGround), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class GroundChunks : MonoBehaviour
    {
        private const float SlopeStep = 0.1f; // 구덩이 기울기를 재는 간격 (m)

        [Tooltip("격자 간격 (m). 작을수록 구덩이가 매끈하고 무겁다")]
        [SerializeField, Range(0.25f, 2f)] private float _cell = 0.5f;
        [Tooltip("조각 한 변의 칸 수")]
        [SerializeField, Range(4, 64)] private int _cellsPerChunk = 16;
        [Tooltip("파여서 드러난 흙. 이 깊이보다 깊은 삼각형에 입힌다 (삼각형 단위라 테두리가 각지게 깨진 모양)")]
        [SerializeField] private Material _soil;
        [SerializeField, Min(0.01f)] private float _soilDepth = 0.06f;

        private sealed class Chunk
        {
            public Mesh Mesh;
            public MeshCollider Collider;
            public MeshRenderer Renderer;
            public int[] Triangles;
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public float[] Depths;
            public int2 FirstCell;
            public bool Dirty;
        }

        private PlanetGround _ground;
        private PlanetSurface _surface;
        private Chunk[] _chunks; // 행성 밖 조각은 null
        private int _perSide;
        private Material[] _intact, _dug;
        private readonly List<int> _groundTriangles = new List<int>();
        private readonly List<int> _soilTriangles = new List<int>();

        private void Awake()
        {
            _ground = GetComponent<PlanetGround>();
            _surface = _ground.CreateSurface();
            _ground.Dug += HandleDug;
            Build();
            enabled = false;
        }

        private void OnDestroy()
        {
            _ground.Dug -= HandleDug;
            if (_chunks == null) return;
            foreach (Chunk chunk in _chunks)
                if (chunk != null) Destroy(chunk.Mesh);
        }

        private void Build()
        {
            var source = GetComponent<MeshRenderer>();
            var sourceCollider = GetComponent<MeshCollider>();
            int side = _cellsPerChunk + 1;
            _intact = new[] { source.sharedMaterial };
            _dug = new[] { source.sharedMaterial, _soil };
            _perSide = 2 * (int)math.ceil(_surface.WalkRadius / (_cell * _cellsPerChunk));
            _chunks = new Chunk[_perSide * _perSide];

            var triangles = new List<int>(_cellsPerChunk * _cellsPerChunk * 6);
            for (int i = 0; i < _chunks.Length; i++)
            {
                int2 first = (new int2(i % _perSide, i / _perSide) - _perSide / 2) * _cellsPerChunk;
                CollectTriangles(first, triangles);
                if (triangles.Count == 0) continue;

                var go = new GameObject("GroundChunk", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                var chunk = new Chunk
                {
                    FirstCell = first,
                    Triangles = triangles.ToArray(),
                    Vertices = new Vector3[side * side],
                    Normals = new Vector3[side * side],
                    Depths = new float[side * side],
                    Mesh = new Mesh { name = "GroundChunk" },
                    Collider = go.GetComponent<MeshCollider>(),
                    Renderer = go.GetComponent<MeshRenderer>(),
                };
                chunk.Mesh.MarkDynamic();
                go.GetComponent<MeshFilter>().sharedMesh = chunk.Mesh;
                chunk.Renderer.shadowCastingMode = source.shadowCastingMode;
                chunk.Collider.sharedMaterial = sourceCollider.sharedMaterial;
                chunk.Collider.cookingOptions = MeshColliderCookingOptions.UseFastMidphase; // 격자라 겹친 점·찌그러진 면을 정리할 필요가 없다
                _chunks[i] = chunk;
                Shape(chunk, float2.zero, float.PositiveInfinity);
                Upload(chunk);
            }
            source.enabled = false;
            sourceCollider.enabled = false;
        }

        // 행성 안에 한 점이라도 걸친 칸만
        private void CollectTriangles(int2 first, List<int> triangles)
        {
            triangles.Clear();
            int side = _cellsPerChunk + 1;
            for (int z = 0; z < _cellsPerChunk; z++)
                for (int x = 0; x < _cellsPerChunk; x++)
                {
                    int2 c = first + new int2(x, z);
                    if (!IsInside(c) && !IsInside(c + new int2(1, 0)) && !IsInside(c + new int2(0, 1)) && !IsInside(c + 1)) continue;
                    int a = z * side + x, b = a + 1, d = a + side, e = d + 1;
                    triangles.Add(a); triangles.Add(d); triangles.Add(b);
                    triangles.Add(b); triangles.Add(d); triangles.Add(e);
                }
        }

        private bool IsInside(int2 point) => math.length((float2)point * _cell) < _surface.WalkRadius;

        private void HandleDug(Crater crater)
        {
            float size = _cell * _cellsPerChunk;
            int2 min = (int2)math.floor((crater.Center - crater.Radius) / size) + _perSide / 2;
            int2 max = (int2)math.floor((crater.Center + crater.Radius) / size) + _perSide / 2;
            min = math.max(min, 0);
            max = math.min(max, _perSide - 1);
            for (int z = min.y; z <= max.y; z++)
                for (int x = min.x; x <= max.x; x++)
                {
                    Chunk chunk = _chunks[z * _perSide + x];
                    if (chunk == null) continue;
                    Shape(chunk, crater.Center, crater.Radius + SlopeStep);
                    chunk.Dirty = true;
                }
            enabled = true; // 한 프레임에 여러 개 파여도 (늦은 접속) 메시와 충돌은 조각마다 한 번만 올린다
        }

        private void LateUpdate()
        {
            foreach (Chunk chunk in _chunks)
                if (chunk != null && chunk.Dirty) Upload(chunk);
            enabled = false;
        }

        // 그 원 안에 있는 격자점만 높이와 법선을 지금 땅으로 다시 쓴다 (구덩이가 쌓여도 새로 파인 넓이만큼만 일한다)
        private void Shape(Chunk chunk, float2 center, float radius)
        {
            int side = _cellsPerChunk + 1;
            for (int i = 0; i < chunk.Vertices.Length; i++)
            {
                float2 p = (float2)(chunk.FirstCell + new int2(i % side, i / side)) * _cell;
                float r = math.length(p);
                if (r > _surface.WalkRadius) p *= _surface.WalkRadius / r;
                if (math.distancesq(p, center) > radius * radius) continue;
                // 시작할 때는 PlanetGround.Awake보다 먼저 올 수 있어 땅 모양은 직접 만든 것을 쓴다
                float depth = _ground.Craters != null ? _ground.Craters.DepthAt(p) : 0f;
                chunk.Depths[i] = depth;
                chunk.Vertices[i] = new Vector3(p.x, _surface.HeightAt(p) - depth, p.y);
                chunk.Normals[i] = NormalAt(p);
            }
        }

        private void Upload(Chunk chunk)
        {
            chunk.Mesh.SetVertices(chunk.Vertices);
            chunk.Mesh.SetNormals(chunk.Normals);
            SplitSoil(chunk);
            chunk.Collider.sharedMesh = null; // 같은 메시라도 다시 넣어야 충돌 모양이 갱신된다
            chunk.Collider.sharedMesh = chunk.Mesh;
            chunk.Dirty = false;
        }

        // 파인 삼각형은 흙 재질로 (안 파인 조각은 재질 하나 그대로)
        private void SplitSoil(Chunk chunk)
        {
            _groundTriangles.Clear();
            _soilTriangles.Clear();
            int[] t = chunk.Triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                bool soil = chunk.Depths[t[i]] + chunk.Depths[t[i + 1]] + chunk.Depths[t[i + 2]] > _soilDepth * 3f;
                List<int> into = soil ? _soilTriangles : _groundTriangles;
                into.Add(t[i]); into.Add(t[i + 1]); into.Add(t[i + 2]);
            }
            bool dug = _soilTriangles.Count > 0;
            chunk.Mesh.subMeshCount = dug ? 2 : 1;
            chunk.Mesh.SetTriangles(_groundTriangles, 0);
            if (dug) chunk.Mesh.SetTriangles(_soilTriangles, 1);
            chunk.Renderer.sharedMaterials = dug ? _dug : _intact;
        }

        private Vector3 NormalAt(float2 p)
        {
            float3 n = _surface.NormalAt(p);
            CraterField craters = _ground.Craters;
            if (craters == null || craters.Count == 0) return n;
            n /= n.y;
            n.x += (craters.DepthAt(p + new float2(SlopeStep, 0f)) - craters.DepthAt(p - new float2(SlopeStep, 0f))) / (2f * SlopeStep);
            n.z += (craters.DepthAt(p + new float2(0f, SlopeStep)) - craters.DepthAt(p - new float2(0f, SlopeStep))) / (2f * SlopeStep);
            return math.normalize(n);
        }
    }
}
