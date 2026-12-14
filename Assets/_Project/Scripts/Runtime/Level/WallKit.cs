using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 부서지는 벽의 재료와 수치. 모델을 바꾸려면 여기 칸만 바꾸면 된다 (Art/Models/Walls, Read/Write 켜짐 필요).
    /// 겉조각: 1×1×두께, 원점 = 뒷면 아래 가운데, 앞 = +Z. 모서리·심·덮개: 원점 = 바닥 가운데.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Level/Wall Kit")]
    public sealed class WallKit : ScriptableObject
    {
        [SerializeField] private Material _material;
        [SerializeField] private Mesh[] _pieces;
        [SerializeField] private Mesh[] _corners;
        [SerializeField] private Mesh _core;
        [SerializeField] private Mesh _cap;
        [Tooltip("깨진 가장자리와 바닥에 박히는 돌조각 (큰 것부터)")]
        [SerializeField] private Mesh[] _chunks;

        [Header("치수 (모델과 맞춤)")]
        [SerializeField, Min(0.1f)] private float _pieceSize = 1f;
        [SerializeField, Min(0.05f)] private float _shell = 0.4f;
        [SerializeField, Min(0f)] private float _capHeight = 0.2f;

        [Header("박았을 때 떨어지는 단 수")]
        [SerializeField, Range(1, WallBreakRules.MaxRowsPerColumn)] private int _centerRows = 2;
        [SerializeField, Range(0, WallBreakRules.MaxRowsPerColumn)] private int _sideRows = 1;

        [Header("깨진 가장자리")]
        [SerializeField, Range(0, 6)] private int _chunksPerEdge = 3;
        [SerializeField, Range(0, 10)] private int _rubblePerColumn = 6;
        [SerializeField] private Vector2 _chunkScale = new Vector2(1.3f, 2.2f);

        public Material Material => _material;
        public IReadOnlyList<Mesh> Pieces => _pieces;
        public IReadOnlyList<Mesh> Corners => _corners;
        public Mesh Core => _core;
        public Mesh Cap => _cap;
        public IReadOnlyList<Mesh> Chunks => _chunks;
        public float PieceSize => _pieceSize;
        public float Shell => _shell;
        public float CapHeight => _capHeight;
        public int CenterRows => _centerRows;
        public int SideRows => _sideRows;
        public int ChunksPerEdge => _chunksPerEdge;
        public int RubblePerColumn => _rubblePerColumn;
        public Vector2 ChunkScale => _chunkScale;
    }
}
