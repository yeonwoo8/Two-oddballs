using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 융합 수치: 조준 손맛, 조준선 공유, 교차 판정, 합체 구체와 유도탄.
    /// 3단계 충전·공명 게이지 비용·엘리트 우선 목표는 다음 단계에서 추가.
    /// </summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Combat/Fusion Settings", fileName = "FusionSettings")]
    public sealed class FusionSettings : ScriptableObject
    {
        [Header("조준 중")]
        [Tooltip("조준 중 이동 속도 배율")]
        [SerializeField, Range(0.1f, 1f)] private float _aimMoveMultiplier = 0.6f;

        [Header("카메라")]
        [Tooltip("조준 방향으로 시야를 미는 거리 (m)")]
        [SerializeField, Min(0f)] private float _lookAheadDistance = 4f;
        [Tooltip("조준 중 카메라 거리 배율 (1보다 작으면 다가감 = 줌 인)")]
        [SerializeField, Range(0.5f, 1f)] private float _zoomScale = 0.85f;
        [Tooltip("카메라가 따라가는 빠르기 (클수록 빠름)")]
        [SerializeField, Min(0.1f)] private float _cameraSharpness = 6f;

        [Header("조준선")]
        [SerializeField, Min(0.005f)] private float _aimLineWidth = 0.06f;
        [Tooltip("조준 중 동료에게 조준 방향을 보내는 횟수 (초당, Unreliable)")]
        [SerializeField, Range(1f, 60f)] private float _aimSendRate = 15f;
        [Tooltip("이 시간 동안 조준 방향을 못 받으면 조준 안 하는 것으로 본다 (초)")]
        [SerializeField, Min(0.05f)] private float _aimStaleSeconds = 0.5f;

        [Header("교차 판정")]
        [Tooltip("두 조준선 사이 최소 각도 (도). 거의 평행하면 교차점이 멀고 불안정")]
        [SerializeField, Range(1f, 89f)] private float _minCrossAngle = 20f;
        [Tooltip("서버가 교차를 다시 확인하는 간격 (초). 조준 입력 전송(초당 15회)과 비슷하게")]
        [SerializeField, Range(0.02f, 0.2f)] private float _approvalInterval = 0.05f;
        [Tooltip("교차가 잠깐 깨져도 승인을 유지하는 시간 (초). 손 떨림에 끊기지 않게")]
        [SerializeField, Range(0f, 0.5f)] private float _approvalHoldSeconds = 0.15f;
        [Tooltip("교차점이 이만큼 넘게 움직일 때만 다시 보낸다 (m)")]
        [SerializeField, Min(0.01f)] private float _approvalPointEpsilon = 0.1f;

        [Header("합체 구체")]
        [Tooltip("구체 크기 (반지름, m). 탄 두 개를 합친 느낌")]
        [SerializeField, Min(0.05f)] private float _orbRadius = 0.35f;
        [Tooltip("합체 후 스스로 출발하기까지 (초)")]
        [SerializeField, Range(0f, 3f)] private float _orbLaunchDelay = 1.5f;

        [Header("유도탄")]
        [SerializeField, Min(0.1f)] private float _homingSpeed = 14f;
        [Tooltip("초당 최대 회전 각도. 작을수록 크게 돌아서 간다")]
        [SerializeField, Min(1f)] private float _homingTurnRate = 300f;
        [Tooltip("이 시간 안에 못 맞히면 그 자리에서 터진다 (초)")]
        [SerializeField, Min(0.1f)] private float _homingMaxSeconds = 4f;
        [Tooltip("구체에서 목표를 찾는 반경 (m)")]
        [SerializeField, Min(1f)] private float _targetSearchRadius = 30f;

        [Header("폭발 (궁극기급)")]
        [SerializeField, Min(0.1f)] private float _blastRadius = 5f;
        [SerializeField, Min(0)] private int _blastDamage = 120;
        [Tooltip("화면 흔들림 세기")]
        [SerializeField, Min(0f)] private float _shakeForce = 1.2f;

        public float AimMoveMultiplier => _aimMoveMultiplier;
        public float LookAheadDistance => _lookAheadDistance;
        public float ZoomScale => _zoomScale;
        public float CameraSharpness => _cameraSharpness;
        public float AimLineWidth => _aimLineWidth;
        public float AimSendInterval => 1f / _aimSendRate;
        public float AimStaleSeconds => _aimStaleSeconds;
        public float MinCrossAngle => _minCrossAngle;
        public float ApprovalInterval => _approvalInterval;
        public float ApprovalHoldSeconds => _approvalHoldSeconds;
        public float ApprovalPointEpsilon => _approvalPointEpsilon;
        public float OrbRadius => _orbRadius;
        public float OrbLaunchDelay => _orbLaunchDelay;
        public float HomingSpeed => _homingSpeed;
        public float HomingTurnRate => _homingTurnRate;
        public float HomingMaxSeconds => _homingMaxSeconds;
        public float TargetSearchRadius => _targetSearchRadius;
        public float BlastRadius => _blastRadius;
        public int BlastDamage => _blastDamage;
        public float ShakeForce => _shakeForce;
    }
}
