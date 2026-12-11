using UnityEngine;

namespace Game.Combat
{
    /// <summary>광맥 수치 (기획서 9장 "광맥 설정"). 행성마다 하나씩 만들 수 있다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Vein Settings", fileName = "VeinSettings")]
    public sealed class VeinSettings : ScriptableObject
    {
        [Header("캐기")]
        [SerializeField, Min(0.1f)] private float _soloSeconds = 3f;
        [SerializeField, Min(0.1f)] private float _duoSeconds = 1.5f;
        [Tooltip("손을 놓으면 가득 → 0까지 줄어드는 시간 (초)")]
        [SerializeField, Min(0.1f)] private float _decaySeconds = 10f;
        [Tooltip("캘 수 있는 거리 (m, XZ, 광맥 중심부터)")]
        [SerializeField, Min(0.1f)] private float _range = 1.8f;
        [Tooltip("서버 검증 여유 (m). 서버가 보는 플레이어 위치는 보간 때문에 조금 늦다")]
        [SerializeField, Min(0f)] private float _serverTolerance = 0.5f;

        [Header("보상")]
        [SerializeField] private ItemData _rewardItem;
        [SerializeField, Min(1)] private int _rewardCount = 5;

        [Header("다시 생김")]
        [Tooltip("다 캔 뒤 다시 생기기까지 (초)")]
        [SerializeField, Min(1f)] private float _respawnSeconds = 60f;

        public float Range => _range;
        public float ServerTolerance => _serverTolerance;
        public ItemData RewardItem => _rewardItem;
        public int RewardCount => _rewardCount;

        public VeinParams ToParams() => new VeinParams(_soloSeconds, _duoSeconds, _decaySeconds, _respawnSeconds);
    }
}
