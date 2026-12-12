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

        [Header("앞 갑옷")]
        [Tooltip("정면에서 좌우로 이 각도 안에 맞은 탄은 피해가 준다 (도). 0 = 갑옷 없음")]
        [SerializeField, Range(0f, 180f)] private float _frontHalfAngle;
        [Tooltip("정면 피해 감소 (0.7 = 70% 덜 받음). 반응 폭발·융합에는 적용하지 않는다")]
        [SerializeField, Range(0f, 1f)] private float _frontDamageReduction;
        [Tooltip("행성의 엘리트 (처치하면 엘리트 알림)")]
        [SerializeField] private bool _isElite;

        [Header("공격 (예고 후 근접)")]
        [Tooltip("한 번 칠 때 피해")]
        [SerializeField, Min(0)] private int _attackDamage = 10;
        [Tooltip("공격 범위 (m, 몸 중심 사이 XZ 거리). 멈추는 거리보다 조금 길게")]
        [SerializeField, Min(0.1f)] private float _attackRange = 1.6f;
        [Tooltip("예고 시간 (초). 몸을 뒤로 젖히고, 끝나는 순간 범위 안이면 맞는다")]
        [SerializeField, Min(0.05f)] private float _attackWindup = 0.5f;
        [Tooltip("친 뒤 쉬는 시간 (초)")]
        [SerializeField, Min(0f)] private float _attackRecover = 1.5f;

        [Header("겉모습")]
        [Tooltip("머리 위 체력 바 높이 (m, 발 기준)")]
        [SerializeField, Min(0f)] private float _healthBarHeight = 1.6f;
        [Tooltip("죽을 때 그 자리에 띄워 쓰러지게 할 모양 (Animator에 Die 트리거). 비우면 바로 사라짐")]
        [SerializeField] private GameObject _deathVisual;
        [Tooltip("쓰러지는 모양을 남겨 두는 시간 (초, Death 클립 길이 이상)")]
        [SerializeField, Min(0f)] private float _deathVisualSeconds = 0.75f;

        [Header("이동")]
        [SerializeField, Min(0f)] private float _moveSpeed = 2.5f;
        [Tooltip("대상과 이 거리 안이면 멈춘다 (m)")]
        [SerializeField, Min(0f)] private float _stopDistance = 1.2f;
        [Tooltip("이 거리 안의 다른 몬스터에게서 밀려난다 (m)")]
        [SerializeField, Min(0f)] private float _separationRadius = 1.2f;
        [SerializeField, Min(0f)] private float _separationWeight = 1.5f;
        [Tooltip("경로를 다시 계산하는 간격 (초)")]
        [SerializeField, Min(0.05f)] private float _repathInterval = 0.25f;
        [Tooltip("걸림 판정: 이 시간(초) 동안")]
        [SerializeField, Min(0.1f)] private float _stuckWindow = 0.5f;
        [Tooltip("걸림 판정: 이 거리(m)도 못 움직이면 → 다음 꺾이는 점으로 넘기고 경로 다시")]
        [SerializeField, Min(0.01f)] private float _stuckMinDistance = 0.2f;

        public int MaxHealth => _maxHealth;
        public float Radius => _radius;
        public float FrontHalfAngle => _frontHalfAngle;
        public float FrontDamageReduction => _frontDamageReduction;
        public bool IsElite => _isElite;
        public float RepathInterval => _repathInterval;
        public float HealthBarHeight => _healthBarHeight;
        public GameObject DeathVisual => _deathVisual;
        public float DeathVisualSeconds => _deathVisualSeconds;
        public float StuckWindow => _stuckWindow;
        public float StuckMinDistance => _stuckMinDistance;

        /// <summary>공격 수치 (<see cref="EnemyAttackRules"/>).</summary>
        public EnemyAttackParams ToAttackParams() => new EnemyAttackParams(_attackRange, _attackWindup, _attackRecover, _attackDamage);

        public SteeringParams ToSteering() => new SteeringParams(_moveSpeed, _stopDistance, _separationRadius, _separationWeight);
    }
}
