using Game.Player;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 에너지탄 하나의 겉모습 (풀에서 재사용). 위치는 <see cref="BoltSystem"/>이 넣는다.
    /// 머리는 쏜 사람 스킨의 구슬 모델(<see cref="SkinData.BoltMesh"/>, 팔레트 재질), 없으면 기본 구에 에너지 색. 궤적은 에너지 색.
    /// 실행: 모두, 로컬.
    /// </summary>
    public sealed class BoltView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private TrailRenderer _trail;
        [Tooltip("탄 머리")]
        [SerializeField] private Renderer _head;
        [SerializeField] private MeshFilter _headFilter;
        [Tooltip("스킨 번호 → 구슬 모델")]
        [SerializeField] private SkinCatalog _skins;
        [Tooltip("구슬 모델에 쓸 재질 (팔레트)")]
        [SerializeField] private Material _orbMaterial;
        [Tooltip("구슬 모델일 때 크기 배율 (기본 구 대비)")]
        [SerializeField, Min(0.01f)] private float _orbScale = 2.2f;

        private MaterialPropertyBlock _block;
        private Mesh _defaultMesh;
        private Material _defaultMaterial;
        private Vector3 _baseScale;

        private void Awake()
        {
            _defaultMesh = _headFilter != null ? _headFilter.sharedMesh : null;
            _defaultMaterial = _head != null ? _head.sharedMaterial : null;
            _baseScale = transform.localScale;
        }

        /// <summary>모양·색을 정한다 (풀에서 꺼낼 때마다). 할당 없음.</summary>
        public void SetLook(Color color, int skinIndex)
        {
            SkinData skin = _skins != null ? _skins.Get(skinIndex) : null;
            Mesh orb = skin != null ? skin.BoltMesh : null;
            bool useOrb = orb != null && _headFilter != null && _orbMaterial != null;

            if (_head != null)
            {
                if (_headFilter != null) _headFilter.sharedMesh = useOrb ? orb : _defaultMesh;
                _head.sharedMaterial = useOrb ? _orbMaterial : _defaultMaterial;
                _block ??= new MaterialPropertyBlock();
                _block.SetColor(BaseColorId, useOrb ? Color.white : color); // 구슬 모델은 팔레트 색 그대로
                _head.SetPropertyBlock(_block);
            }
            transform.localScale = useOrb ? _baseScale * _orbScale : _baseScale;
            if (_trail != null)
            {
                _trail.startColor = color;
                _trail.endColor = new Color(color.r, color.g, color.b, 0f);
            }
        }

        /// <summary>재사용 시작: 위치를 옮기고 이전 궤적 꼬리를 지운다.</summary>
        public void Place(Vector3 position)
        {
            transform.position = position;
            if (_trail != null) _trail.Clear();
        }

        /// <summary>매 프레임 위치.</summary>
        public void MoveTo(Vector3 position) => transform.position = position;
    }
}
