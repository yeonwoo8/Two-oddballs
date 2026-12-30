using UnityEngine;

namespace Game.Combat
{
    /// <summary>드롭·줍기 수치.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Loot Settings", fileName = "LootSettings")]
    public sealed class LootSettings : ScriptableObject
    {
        [Header("줍기 (E)")]
        [Tooltip("E 한 번에 이 반경(m, XZ) 안의 뭉치를 전부 줍는다")]
        [SerializeField, Min(0.1f)] private float _pickupRadius = 1.5f;
        [Tooltip("서버 검증 여유 (m). 서버가 보는 플레이어 위치는 보간 때문에 조금 늦다")]
        [SerializeField, Min(0f)] private float _serverTolerance = 0.5f;

        [Header("바닥 뭉치")]
        [Tooltip("이 시간(초)이 지나면 사라진다 (우주선 안도 같다). 행성 뭉치는 행성에 아무도 없으면 바로 정리")]
        [SerializeField, Min(1f)] private float _lifetime = 60f;
        [Tooltip("몬스터가 죽은 자리 주변에 흩뿌리는 반경 (m)")]
        [SerializeField, Min(0f)] private float _scatterRadius = 0.7f;

        [Header("가방에서 떨어뜨리기")]
        [Tooltip("캐릭터 앞 몇 m에 떨어지나 (줍기 반경보다 멀어야 바로 되줍지 않는다)")]
        [SerializeField, Min(0f)] private float _dropDistance = 2f;
        [Tooltip("이 거리 안에 같은 아이템 뭉치가 있으면 합친다 (m)")]
        [SerializeField, Min(0f)] private float _mergeRadius = 1.2f;

        public float PickupRadius => _pickupRadius;
        public float ServerTolerance => _serverTolerance;
        public float Lifetime => _lifetime;
        public float ScatterRadius => _scatterRadius;
        public float DropDistance => _dropDistance;
        public float MergeRadius => _mergeRadius;
    }
}
