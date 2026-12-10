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
        [Tooltip("머리를 노리고 그 몬스터를 맞히면 피해 배율")]
        [SerializeField, Min(1f)] private float _headshotMultiplier = 2f;
        [Tooltip("쏠 때 화면 반동 세기 (Cinemachine Impulse)")]
        [SerializeField, Min(0f)] private float _recoilForce = 0.15f;

        [Header("과열 (탄약 대신)")]
        [Tooltip("한 발에 오르는 열")]
        [SerializeField, Min(0f)] private float _heatPerShot = 10f;
        [SerializeField, Min(1f)] private float _heatMax = 100f;
        [Tooltip("최대에 닿아 잠긴 뒤 이 열까지 식으면 풀린다")]
        [SerializeField, Min(0f)] private float _heatUnlockAt = 60f;
        [Tooltip("마지막 발사 후 이 시간(초)이 지나야 식기 시작")]
        [SerializeField, Min(0f)] private float _heatCoolDelay = 0.5f;
        [Tooltip("초당 식는 열")]
        [SerializeField, Min(0.1f)] private float _heatCoolPerSecond = 50f;

        public float FireInterval => _fireInterval;
        public float MuzzleDistance => _muzzleDistance;
        public float MuzzleHeight => _muzzleHeight;
        public int Damage => _damage;
        /// <summary>헤드샷 피해 (<see cref="HeadshotRules"/>).</summary>
        public int HeadshotDamage => HeadshotRules.Damage(_damage, _headshotMultiplier, true);
        public float RecoilForce => _recoilForce;
        public float BoltSpeed => _speed;
        /// <summary>최대 사거리 (m, 튕김 없이 수명 동안 가는 거리). 조준선 길이.</summary>
        public float Range => _speed * _lifetimeSeconds;

        /// <summary>과열 규칙 수치.</summary>
        public HeatParams ToHeatParams() =>
            new HeatParams(_heatPerShot, _heatMax, Mathf.Min(_heatUnlockAt, _heatMax), _heatCoolDelay, _heatCoolPerSecond);

        /// <summary>시뮬레이션용 수치.</summary>
        public BoltParams ToParams() =>
            new BoltParams(_speed, _maxBounces, Mathf.Max(1, Mathf.RoundToInt(_lifetimeSeconds * CombatTick.Rate)), _radius);
    }
}
