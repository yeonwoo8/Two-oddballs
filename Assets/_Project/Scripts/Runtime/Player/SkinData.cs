using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 캐릭터 스킨 하나. 외형 프리팹은 Animator(Avatar + Controller)까지 갖춘 상태여야 한다.
    /// 새 스킨 = 이 에셋 하나 + <see cref="SkinCatalog"/>에 추가. 코드 수정 없음.
    /// </summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Skin", fileName = "Skin_")]
    public sealed class SkinData : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [Tooltip("Player의 VisualRoot 밑에 생성된다. 원점 = 발 중앙, 정면 = +Z. 로직·콜라이더 없이 보이는 것만.")]
        [SerializeField] private GameObject _visualPrefab;
        [Tooltip("이 캐릭터의 에너지 색 (탄·궤적, 나중에 두 색 반응의 표식)")]
        [SerializeField] private Color _energyColor = Color.white;
        [Tooltip("이 캐릭터가 쏜 에너지탄 머리 모양 (비우면 기본 구에 에너지 색)")]
        [SerializeField] private Mesh _boltMesh;

        [Tooltip("HUD 초상화 (Tools/ui에서 만든다)")]
        [SerializeField] private Sprite _portrait;

        public string DisplayName => _displayName;
        public Sprite Portrait => _portrait;
        public GameObject VisualPrefab => _visualPrefab;
        public Color EnergyColor => _energyColor;
        public Mesh BoltMesh => _boltMesh;
    }
}
