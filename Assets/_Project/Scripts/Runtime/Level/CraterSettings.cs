using UnityEngine;

namespace Game.Level
{
    /// <summary>융합 폭발이 땅을 파는 모양과 한계.</summary>
    [CreateAssetMenu(menuName = "Game/Level/Crater Settings")]
    public sealed class CraterSettings : ScriptableObject
    {
        [SerializeField, Min(0.5f)] private float _radius = 3f;
        [SerializeField, Min(0.05f)] private float _depth = 0.7f;
        [Tooltip("이보다 얕게밖에 못 파면 파지 않는다 (벽·광맥 바로 옆)")]
        [SerializeField, Min(0.01f)] private float _minDepth = 0.15f;
        [Tooltip("땅 경사 + 구덩이 경사의 한계 (도). 플레이어 Slope Limit(45)보다 작게")]
        [SerializeField, Range(10f, 44f)] private float _maxSlopeDegrees = 40f;
        [Tooltip("벽·광맥·가장자리에서 이 거리에 걸쳐 온전한 깊이가 된다 (m)")]
        [SerializeField, Min(0.1f)] private float _fade = 1.5f;
        [Tooltip("행성 하나에 팔 수 있는 최대 수. 넘으면 더 파지 않는다 (메우면 안에 서 있던 사람이 땅에 묻힌다)")]
        [SerializeField, Range(1, 255)] private int _maxCount = 64;

        public float Radius => _radius;
        public float Depth => _depth;
        public float MinDepth => _minDepth;
        public float MaxSlopeDegrees => _maxSlopeDegrees;
        public float Fade => _fade;
        public int MaxCount => _maxCount;
    }
}
