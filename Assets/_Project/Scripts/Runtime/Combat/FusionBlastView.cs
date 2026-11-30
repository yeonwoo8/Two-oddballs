using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 폭발 연출 (반응 폭발, 합체 구체 폭발): 구가 반경까지 커지며 사라진다.
    /// 반응은 적당 쿨타임, 합체 구체는 게이지가 있어 자주 생기지 않아 풀링하지 않는다 (잦아지면 풀링).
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
        public void Play(float radius) => Play(radius, _color);

        /// <summary>색을 정해 폭발 (반응 폭발과 합체 구체 폭발이 같은 연출을 다른 색으로 쓴다).</summary>
        public void Play(float radius, Color color)
        {
            _color = color;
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
