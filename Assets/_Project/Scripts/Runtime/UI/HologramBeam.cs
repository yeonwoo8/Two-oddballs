using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방에서 패널로 퍼지는 빛 (삼각형 하나, 패널 쪽으로 갈수록 옅어진다).
    /// 실행: 각자 로컬 (<see cref="BackpackHologramView"/>가 열려 있을 때만 자리를 준다).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class HologramBeam : MaskableGraphic
    {
        [Tooltip("패널에 닿는 쪽의 진하기 (가방 쪽 = 1)")]
        [SerializeField, Range(0f, 1f)] private float _farAlpha = 0.15f;

        private Vector2 _source, _edgeTop, _edgeBottom;

        /// <summary>빛의 세 꼭짓점 (이 오브젝트의 로컬 좌표).</summary>
        public void SetPoints(Vector2 source, Vector2 edgeTop, Vector2 edgeBottom)
        {
            _source = source;
            _edgeTop = edgeTop;
            _edgeBottom = edgeBottom;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color far = color;
            far.a *= _farAlpha;
            vh.AddVert(_source, color, Vector4.zero);
            vh.AddVert(_edgeTop, far, Vector4.zero);
            vh.AddVert(_edgeBottom, far, Vector4.zero);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
