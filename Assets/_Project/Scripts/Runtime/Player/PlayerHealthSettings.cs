using UnityEngine;

namespace Game.Player
{
    /// <summary>플레이어 체력·부활 수치. 귀환 준비·재출격 쿨타임이 생기면 같은 곳에 더한다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Player Health Settings", fileName = "PlayerHealthSettings")]
    public sealed class PlayerHealthSettings : ScriptableObject
    {
        [SerializeField, Min(1)] private int _maxHealth = 100;
        [Tooltip("죽은 뒤 우주선에서 다시 출격할 수 있을 때까지 (초). 첫 테스트값: 동료가 잠깐 혼자 버티는 상황 확인용")]
        [SerializeField, Min(0f)] private float _respawnWaitSeconds = 5f;

        public int MaxHealth => _maxHealth;
        public float RespawnWaitSeconds => _respawnWaitSeconds;
    }
}
