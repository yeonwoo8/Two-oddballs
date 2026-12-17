using UnityEngine;

namespace Game.Combat
{
    /// <summary>발사 이벤트 네트워크 허용치. 무기마다 다른 값이 아니라 네트워크 환경에 대한 값이라 무기 데이터와 분리.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Combat/Combat Net Settings", fileName = "CombatNetSettings")]
    public sealed class CombatNetSettings : ScriptableObject
    {
        [Tooltip("연사 간격 허용 오차 (초)")]
        [SerializeField, Min(0f)] private float _intervalTolerance = 0.03f;
        [Tooltip("총구 거리에 더해 허용하는 원점 오차 (m). 서버가 본 위치는 지연만큼 뒤처진다 (이동 속도 × 지연)")]
        [SerializeField, Min(0f)] private float _originSlack = 1.5f;
        [Tooltip("받아 주는 가장 오래된 발사 (초). 클라 시계 차이 + 전달 시간 + 재전송 여유 (왕복 300ms면 평소에도 약 0.4초)")]
        [SerializeField, Min(0.05f)] private float _maxLagSeconds = 1f;
        [Tooltip("서버 시각보다 앞선 발사 허용 (초)")]
        [SerializeField, Min(0f)] private float _maxFutureSeconds = 0.1f;
        [Tooltip("늦게 받은 탄을 앞당기는 최대 시간 (초). 넘는 지연은 그만큼 뒤처져 보인다")]
        [SerializeField, Min(0f)] private float _maxCatchUpSeconds = 0.25f;
        [Tooltip("소유자: 서버 시각 추정이 이만큼까지 뒤로 튀면 직전 발사 기준으로 발사 시각을 바로잡는다 (초)")]
        [SerializeField, Min(0f)] private float _maxClockRewindSeconds = 0.6f;

        /// <summary>소유자가 발사 시각을 바로잡는 최대 폭 (초). <see cref="FireRules.StampFireTime"/>.</summary>
        public float MaxClockRewindSeconds => _maxClockRewindSeconds;

        public FireLimits ToLimits() =>
            new FireLimits(_intervalTolerance, _originSlack, _maxLagSeconds, _maxFutureSeconds, _maxCatchUpSeconds);
    }
}
