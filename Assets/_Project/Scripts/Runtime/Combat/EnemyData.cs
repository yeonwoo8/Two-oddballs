using UnityEngine;

namespace Game.Combat
{
    /// <summary>몬스터 한 종류의 수치. 새 몬스터는 이 에셋을 하나 더 만든다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Combat/Enemy Data", fileName = "EnemyData")]
    public sealed class EnemyData : ScriptableObject
    {
        [Header("체력")]
        [SerializeField, Min(1)] private int _maxHealth = 30;
        [Tooltip("몸 반지름 (m). 탄 명중 판정 원")]
        [SerializeField, Min(0.05f)] private float _radius = 0.5f;

        [Header("이동")]
        [SerializeField, Min(0f)] private float _moveSpeed = 2.5f;
        [Tooltip("대상과 이 거리 안이면 멈춘다 (m)")]
        [SerializeField, Min(0f)] private float _stopDistance = 1.2f;
        [Tooltip("이 거리 안의 다른 몬스터에게서 밀려난다 (m)")]
        [SerializeField, Min(0f)] private float _separationRadius = 1.2f;
        [SerializeField, Min(0f)] private float _separationWeight = 1.5f;
        [Tooltip("경로를 다시 계산하는 간격 (초)")]
        [SerializeField, Min(0.05f)] private float _repathInterval = 0.25f;

        public int MaxHealth => _maxHealth;
        public float Radius => _radius;
        public float RepathInterval => _repathInterval;

        public SteeringParams ToSteering() => new SteeringParams(_moveSpeed, _stopDistance, _separationRadius, _separationWeight);
    }
}
