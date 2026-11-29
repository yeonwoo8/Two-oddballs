using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 융합(우클릭 조준) 수치. 1단계는 조준 손맛(시야·이동·조준선)만, 교차 판정·공명 게이지 수치는 다음 단계에서 추가.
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

        public float AimMoveMultiplier => _aimMoveMultiplier;
        public float LookAheadDistance => _lookAheadDistance;
        public float ZoomScale => _zoomScale;
        public float CameraSharpness => _cameraSharpness;
        public float AimLineWidth => _aimLineWidth;
    }
}
