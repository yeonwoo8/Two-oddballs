using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 엔진의 보석 3개가 게이지만큼 아래에서부터 차오르게 보여 주는 연출 컴포넌트.
    /// 실행 주체: 모두(로컬 연출만). 게이지 값 자체는 서버가 정하고 동기화한 공용 상태를 받아
    /// <see cref="SetFill"/>로 넣어 준다. 이 컴포넌트는 판정을 하지 않는다.
    /// 값이 바뀔 때만 Update를 켜고, 목표에 도달하면 다시 끈다.
    /// </summary>
    [DisallowMultipleComponent]
    public class GemEngineView : MonoBehaviour
    {
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int BottomId = Shader.PropertyToID("_FillBottom");
        private static readonly int TopId = Shader.PropertyToID("_FillTop");

        [Tooltip("행성 순서(Y1, Y2, Y3)대로 GemFill 렌더러. 머티리얼은 TwoOddballs/GemFill 셰이더")]
        [SerializeField] private Renderer[] _gemFills = new Renderer[3];
        [Tooltip("초당 차오르는 양 (0~1 기준). 0.35면 0→100%가 약 3초")]
        [SerializeField, Min(0.01f)] private float _fillSpeed = 0.35f;
        [Tooltip("에디터에서 미리보기용. 플레이 중에는 무시된다")]
        [SerializeField, Range(0f, 1f)] private float[] _editorPreview = { 1f, 0.6f, 0.2f };

        private float[] _current;
        private float[] _target;
        private MaterialPropertyBlock _block;

        /// <summary>보석 개수 (행성 수).</summary>
        public int Count => _gemFills.Length;

        /// <summary>index번 보석의 목표 게이지(0~1)를 정한다. instant면 연출 없이 바로 적용.</summary>
        public void SetFill(int index, float normalized, bool instant = false)
        {
            if (index < 0 || index >= _gemFills.Length) return;
            EnsureInit();
            _target[index] = Mathf.Clamp01(normalized);
            if (instant)
            {
                _current[index] = _target[index];
                Apply(index);
                return;
            }
            enabled = true;
        }

        private void Awake()
        {
            EnsureInit();
            for (int i = 0; i < _gemFills.Length; i++) Apply(i);
            enabled = false;
        }

        private void Update()
        {
            bool moving = false;
            float step = _fillSpeed * Time.deltaTime;   // 연출 전용이라 프레임 시간 사용 OK (시뮬레이션 아님)
            for (int i = 0; i < _gemFills.Length; i++)
            {
                if (_current[i] == _target[i]) continue;
                _current[i] = Mathf.MoveTowards(_current[i], _target[i], step);
                Apply(i);
                moving |= _current[i] != _target[i];
            }
            if (!moving) enabled = false;
        }

        private void EnsureInit()
        {
            if (_current != null && _current.Length == _gemFills.Length) return;
            _current = new float[_gemFills.Length];
            _target = new float[_gemFills.Length];
            _block ??= new MaterialPropertyBlock();
        }

        private void Apply(int i) => ApplyTo(_gemFills[i], _current[i]);

        private void ApplyTo(Renderer r, float fill)
        {
            if (r == null) return;
            Bounds b = r.bounds;            // 월드 기준이라 임포트 회전과 무관
            r.GetPropertyBlock(_block);
            _block.SetFloat(FillId, fill);
            _block.SetFloat(BottomId, b.min.y);
            _block.SetFloat(TopId, b.max.y);
            r.SetPropertyBlock(_block);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            _block ??= new MaterialPropertyBlock();
            for (int i = 0; i < _gemFills.Length; i++)
            {
                float v = i < _editorPreview.Length ? _editorPreview[i] : 0f;
                ApplyTo(_gemFills[i], v);
            }
        }
#endif
    }
}
