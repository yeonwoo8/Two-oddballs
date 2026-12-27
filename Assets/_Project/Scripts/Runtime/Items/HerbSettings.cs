using UnityEngine;

namespace Game.Combat
{
    /// <summary>회복초 수치 (정책 HEAL의 "회복 방법" 표와 같아야 한다).</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Herb Settings", fileName = "HerbSettings")]
    public sealed class HerbSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int _healAmount = 30;
        [Tooltip("쓴 뒤 다시 자라기까지 (초)")]
        [SerializeField, Min(1f)] private float _regrowSeconds = 90f;
        [Tooltip("쓸 수 있는 거리 (m, XZ)")]
        [SerializeField, Min(0.1f)] private float _range = 1.8f;
        [Tooltip("서버 검증 여유 (m). 서버가 보는 게스트 위치는 조금 늦다")]
        [SerializeField, Min(0f)] private float _serverTolerance = 0.5f;

        public int HealAmount => _healAmount;
        public float RegrowSeconds => _regrowSeconds;
        public float Range => _range;
        public float ServerTolerance => _serverTolerance;
    }
}
