using UnityEngine;

namespace Game.Player
{
    /// <summary>클릭 상호작용 공용 수치. 클라는 레이캐스트에, 서버는 거리 검증에 같은 값을 쓴다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Interaction Settings", fileName = "InteractionSettings")]
    public sealed class InteractionSettings : ScriptableObject
    {
        [Tooltip("물건과 플레이어 사이 수평 거리가 이 안이어야 서버가 받아 준다 (m).")]
        [SerializeField, Min(0.5f)] private float _interactRange = 3f;
        [Tooltip("카메라에서 쏘는 클릭 레이 길이 (m).")]
        [SerializeField, Min(1f)] private float _rayLength = 100f;
        [SerializeField] private LayerMask _interactableMask;

        public float InteractRange => _interactRange;
        public float RayLength => _rayLength;
        public LayerMask InteractableMask => _interactableMask;
    }
}
