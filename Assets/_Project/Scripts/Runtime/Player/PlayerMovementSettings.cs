using UnityEngine;

namespace Game.Player
{
    /// <summary>플레이어 이동 수치. 행성 효과(Y2 저속)는 나중에 Modifier로 이 값 위에 얹는다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Movement Settings", fileName = "PlayerMovementSettings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _moveSpeed = 6f;
        [Tooltip("초당 회전 각도")]
        [SerializeField, Min(0f)] private float _turnSpeedDegrees = 720f;
        [Tooltip("행성에서 커서를 따라 돌 때 초당 회전 각도. 빨라야 몸이 다 돌기 전에 탄이 옆구리에서 나가지 않는다")]
        [SerializeField, Min(0f)] private float _aimTurnSpeedDegrees = 2160f;
        [SerializeField] private float _gravity = -25f;
        [Tooltip("땅에 붙어 있을 때 아래로 누르는 속도 (경사·계단에서 뜨지 않게)")]
        [SerializeField] private float _groundedStickVelocity = -2f;

        public float MoveSpeed => _moveSpeed;
        public float TurnSpeedDegrees => _turnSpeedDegrees;
        public float AimTurnSpeedDegrees => _aimTurnSpeedDegrees;
        public float Gravity => _gravity;
        public float GroundedStickVelocity => _groundedStickVelocity;
    }
}
