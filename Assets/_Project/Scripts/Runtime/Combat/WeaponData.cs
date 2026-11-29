using UnityEngine;

namespace Game.Combat
{
    /// <summary>무기 수치. 기본 에너지탄 런처, 나중에 일회용 포도 같은 형식의 에셋으로.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Combat/Weapon Data", fileName = "WeaponData")]
    public sealed class WeaponData : ScriptableObject
    {
        [Header("발사")]
        [Tooltip("연사 간격 (초)")]
        [SerializeField, Min(0.02f)] private float _fireInterval = 0.12f;
        [Tooltip("캐릭터 중심에서 탄이 나오는 거리 (m, 수평)")]
        [SerializeField, Min(0f)] private float _muzzleDistance = 0.7f;
        [Tooltip("탄이 그려지는 높이 (m). 시뮬레이션은 XZ 2D라 높이는 표시용")]
        [SerializeField, Min(0f)] private float _muzzleHeight = 1.0f;

        [Header("탄")]
        [Tooltip("한 발 피해")]
        [SerializeField, Min(0)] private int _damage = 10;
        [SerializeField, Min(0.1f)] private float _speed = 22f;
        [Tooltip("벽·장애물에 튕기는 횟수")]
        [SerializeField, Min(0)] private int _maxBounces = 1;
        [Tooltip("수명 (초). 시뮬레이션 틱으로 바뀐다")]
        [SerializeField, Min(0.05f)] private float _lifetimeSeconds = 1.2f;
        [SerializeField, Min(0f)] private float _radius = 0.15f;

        public float FireInterval => _fireInterval;
        public float MuzzleDistance => _muzzleDistance;
        public float MuzzleHeight => _muzzleHeight;
        public int Damage => _damage;
        public float BoltSpeed => _speed;
        /// <summary>최대 사거리 (m, 튕김 없이 수명 동안 가는 거리). 조준선 길이.</summary>
        public float Range => _speed * _lifetimeSeconds;

        /// <summary>시뮬레이션용 수치.</summary>
        public BoltParams ToParams() =>
            new BoltParams(_speed, _maxBounces, Mathf.Max(1, Mathf.RoundToInt(_lifetimeSeconds * CombatTick.Rate)), _radius);
    }
}
