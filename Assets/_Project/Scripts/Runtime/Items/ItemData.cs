using UnityEngine;

namespace Game.Combat
{
    /// <summary>바닥 뭉치 모양 한 단계: 이 개수부터 이 크기(와 모양).</summary>
    [System.Serializable]
    public struct PileTier
    {
        [Min(1)] public int MinCount;
        [Min(0.01f)] public float Scale;
        [Tooltip("비워 두면 아이템 기본 모양을 크기만 바꾼다. 아트가 들어오면 단계별 모델을 넣는다")]
        public Mesh MeshOverride;
    }

    /// <summary>아이템 한 종류 (보석 조각, 골드 …). 새 아이템은 에셋을 만들고 <see cref="ItemCatalog"/>에 추가한다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Items/Item Data", fileName = "ItemData")]
    public sealed class ItemData : ScriptableObject
    {
        [SerializeField] private string _displayName = "Item";
        [Tooltip("HUD 아이콘. 없으면 색으로만 칠한다")]
        [SerializeField] private Sprite _icon;
        [Tooltip("아이템 색 (보석 게이지 등)")]
        [SerializeField] private Color _color = Color.white;

        [Tooltip("한 사람이 들 수 있는 최대 개수 (0 = 상한 없음). 넘치는 만큼은 바닥에 남는다")]
        [SerializeField, Min(0)] private int _carryLimit;
        [Tooltip("처음 접속할 때 들고 시작하는 개수 (죽은 뒤에는 다시 주지 않는다)")]
        [SerializeField, Min(0)] private int _startAmount;

        [Tooltip("하나 쓰면 회복하는 체력 (0 = 쓰는 아이템이 아님)")]
        [SerializeField, Min(0)] private int _healAmount;

        [Tooltip("가방에서 한 번에 떨어뜨리는 개수")]
        [SerializeField, Min(1)] private int _dropAmount = 1;

        [Tooltip("자석펫이 자동으로 줍나 (정책 PET-02)")]
        [SerializeField] private bool _petCollects;

        [Header("바닥 뭉치")]
        [SerializeField] private Mesh _pileMesh;
        [SerializeField] private Material _pileMaterial;
        [Tooltip("1단계 배율일 때 크기 (m). 메시 기준 배율 — 예: 골드 동전 더미는 납작하게")]
        [SerializeField] private Vector3 _pileBaseScale = new Vector3(0.3f, 0.3f, 0.3f);
        [Tooltip("개수 단계 (MinCount 오름차순). 예: 1개~ 작게, 3개~ 보통, 6개~ 크게")]
        [SerializeField] private PileTier[] _pileTiers =
        {
            new PileTier { MinCount = 1, Scale = 0.8f },
            new PileTier { MinCount = 3, Scale = 1f },
            new PileTier { MinCount = 6, Scale = 1.3f },
        };

        private int[] _tierMinCounts;

        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public Color Color => _color;
        public int CarryLimit => _carryLimit;

        /// <summary>처음 접속할 때 들고 시작하는 개수.</summary>
        public int StartAmount => _startAmount;
        public int HealAmount => _healAmount;
        public int DropAmount => _dropAmount;
        /// <summary>자석펫이 자동으로 줍나.</summary>
        public bool PetCollects => _petCollects;
        public Material PileMaterial => _pileMaterial;
        /// <summary>바닥 뭉치 기본 모양 (단계별 교체 전).</summary>
        public Mesh PileMesh => _pileMesh;
        public Vector3 PileBaseScale => _pileBaseScale;

        /// <summary>개수에 맞는 뭉치 모양과 크기 (<see cref="PileTierRules"/>). 실행: 모두, 표시용.</summary>
        public void GetPile(int count, out Mesh mesh, out float scale)
        {
            mesh = _pileMesh;
            scale = 1f;
            if (_pileTiers == null || _pileTiers.Length == 0) return;
            if (_tierMinCounts == null || _tierMinCounts.Length != _pileTiers.Length)
            {
                _tierMinCounts = new int[_pileTiers.Length]; // 처음 한 번만
                for (int i = 0; i < _pileTiers.Length; i++) _tierMinCounts[i] = _pileTiers[i].MinCount;
            }
            PileTier tier = _pileTiers[PileTierRules.Pick(count, _tierMinCounts)];
            scale = tier.Scale;
            if (tier.MeshOverride != null) mesh = tier.MeshOverride;
        }

#if UNITY_EDITOR
        private void OnValidate() => _tierMinCounts = null; // 인스펙터에서 단계를 고치면 다시 만든다
#endif
    }
}
