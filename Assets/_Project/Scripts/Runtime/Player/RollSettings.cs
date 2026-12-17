using UnityEngine;

namespace Game.Player
{
    /// <summary>구르기 수치 (<see cref="RollRules"/>에 넘긴다). 기획 초안: 4m·0.4초·무적 0.3초·쿨타임 1초.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Roll Settings", fileName = "RollSettings")]
    public sealed class RollSettings : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _distance = 4f;
        [SerializeField, Min(0.05f)] private float _duration = 0.4f;
        [Tooltip("시작부터 무적인 시간 (초). 구르는 시간보다 길면 구르는 시간까지만")]
        [SerializeField, Min(0f)] private float _invulnerableSeconds = 0.3f;
        [Tooltip("구르기가 끝난 뒤 다시 구를 수 있을 때까지 (초)")]
        [SerializeField, Min(0f)] private float _cooldown = 1f;
        [Tooltip("끝 속도 / 시작 속도. 1 = 같은 속도, 작을수록 처음에 확 나가고 끝에 감속")]
        [SerializeField, Range(0f, 1f)] private float _endSpeedRatio = 0.35f;

        [Header("서버 검증")]
        [Tooltip("시작 간격 오차 허용 (초). 클라의 서버 시각 추정 흔들림")]
        [SerializeField, Min(0f)] private float _intervalTolerance = 0.05f;
        [Tooltip("받아 주는 가장 오래된 시작 (초). 발사와 같은 1초")]
        [SerializeField, Min(0.1f)] private float _maxStartAge = 1f;
        [Tooltip("시계가 뒤로 튀었을 때 시작 시각을 최대 얼마나 올려 찍나 (초)")]
        [SerializeField, Min(0f)] private float _maxStampRewind = 0.6f;

        [Header("지연 보정 (게스트 피해 판정 미루기)")]
        [Tooltip("게스트 피해를 미루는 기본 시간 (초). 측정: 게스트가 늦는 정도 ≈ 0.06초 + 왕복 → 여유를 두고 0.1")]
        [SerializeField, Min(0f)] private float _damageDelayBase = 0.1f;
        [Tooltip("미루는 시간 상한 (초). 조작으로 무적을 늘릴 수 있는 폭이기도 하다. 0이면 보정 끔")]
        [SerializeField, Min(0f)] private float _damageDelayMax = 0.4f;

        [Header("충돌")]
        [Tooltip("구르는 동안 통과하는 레이어 (몬스터 몸)")]
        [SerializeField] private LayerMask _passThroughLayers;

        public float IntervalTolerance => _intervalTolerance;
        public float MaxStartAge => _maxStartAge;
        public float MaxStampRewind => _maxStampRewind;
        public float DamageDelayBase => _damageDelayBase;
        public float DamageDelayMax => _damageDelayMax;
        public LayerMask PassThroughLayers => _passThroughLayers;

        /// <summary>순수 규칙에 넘길 수치.</summary>
        public RollParams Params => new RollParams(_distance, _duration, _invulnerableSeconds, _cooldown, _endSpeedRatio);
    }
}
