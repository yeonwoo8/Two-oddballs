using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 융합 1단계 임시 폭발 연출: 구가 반경까지 커지며 사라진다. 융합은 드물어서(쿨타임) 풀링하지 않는다.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class FusionBlastView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer _renderer;
        [SerializeField, Min(0.05f)] private float _duration = 0.35f;
        [SerializeField] private Color _color = new Color(1f, 0.85f, 1f, 1f);

        private MaterialPropertyBlock _block;
        private float _radius;
        private float _startTime;

        /// <summary>폭발을 시작한다. 끝나면 스스로 지운다.</summary>
        public void Play(float radius)
        {
            _radius = radius;
            _startTime = Time.time;
            _block = new MaterialPropertyBlock();
            Apply(0f);
        }

        private void Update()
        {
            float t = (Time.time - _startTime) / _duration;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            Apply(t);
        }

        private void Apply(float t)
        {
            float eased = 1f - (1f - t) * (1f - t); // 빠르게 커졌다가 느려짐
            transform.localScale = Vector3.one * (_radius * 2f * eased);
            Color c = _color;
            c.a *= 1f - t;
            _block.SetColor(BaseColorId, c);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
