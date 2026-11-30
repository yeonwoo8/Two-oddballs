using UnityEngine;

namespace Game.Combat
{
    /// <summary>에너지탄 하나의 겉모습 (풀에서 재사용). 위치는 <see cref="BoltSystem"/>이 넣는다. 색은 쏜 사람의 스킨 색.</summary>
    public sealed class BoltView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private TrailRenderer _trail;
        [Tooltip("탄 머리 (색을 칠한다)")]
        [SerializeField] private Renderer _head;

        private MaterialPropertyBlock _block;

        /// <summary>색을 정한다 (풀에서 꺼낼 때마다). 머리는 그 색, 궤적은 그 색에서 투명으로.</summary>
        public void SetColor(Color color)
        {
            if (_head != null)
            {
                _block ??= new MaterialPropertyBlock();
                _block.SetColor(BaseColorId, color);
                _head.SetPropertyBlock(_block);
            }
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
