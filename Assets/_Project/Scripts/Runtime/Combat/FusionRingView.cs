using UnityEngine;

namespace Game.Combat
{
    /// <summary>교차점 고리 상태.</summary>
    public enum FusionRingState : byte
    {
        Hidden,
        Empty,   // 내 화면 계산으로 두 선이 만남 (아직 승인 전)
        Filled,  // 서버 승인 = 지금 새로 좌클릭하면 융합
    }

    /// <summary>
    /// 교차점 고리를 선으로 그린다. 바닥 원판은 쿼터뷰에서 얇게 눕고 몸에 가려 잘 안 보여서, 굵기를 정할 수 있는 선 고리로.
    /// 빈 고리 = 얇은 흰 테두리, 채운 고리 = 굵고 밝은 테두리가 맥박치며 돈다. 상태가 바뀔 때만 모양을 바꾸고, 채운 고리일 때만 매 프레임 움직인다.
    /// 실행: 각자 로컬 (소유자 화면).
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class FusionRingView : MonoBehaviour
    {
        [SerializeField, Min(8)] private int _segments = 40;
        [SerializeField, Min(0.1f)] private float _radius = 0.9f;

        [Header("빈 고리")]
        [SerializeField, Min(0.01f)] private float _emptyWidth = 0.07f;
        [SerializeField] private Color _emptyColor = new Color(1f, 1f, 1f, 0.75f);

        [Header("채운 고리")]
        [SerializeField, Min(0.01f)] private float _filledWidth = 0.2f;
        [SerializeField] private Color _filledColor = new Color(1f, 0.95f, 0.55f, 1f);
        [Tooltip("맥박 크기 (반지름 비율)")]
        [SerializeField, Range(0f, 0.5f)] private float _pulse = 0.12f;
        [SerializeField] private float _pulseSpeed = 9f;
        [Tooltip("초당 회전 (도)")]
        [SerializeField] private float _spinSpeed = 90f;

        private LineRenderer _line;
        private FusionRingState _state = FusionRingState.Hidden;

        public FusionRingState State => _state;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _line.loop = true;
            _line.positionCount = _segments;
            _line.alignment = LineAlignment.View; // 카메라를 향해 굵기가 유지된다
            BuildCircle(_radius);
            Show(FusionRingState.Hidden, Vector3.zero);
        }

        /// <summary>상태와 위치. 같은 상태면 위치만 옮긴다.</summary>
        public void Show(FusionRingState state, Vector3 position)
        {
            if (state != FusionRingState.Hidden) transform.position = position;
            if (state == _state && _line != null && _line.enabled == (state != FusionRingState.Hidden)) return;
            _state = state;

            bool visible = state != FusionRingState.Hidden;
            _line.enabled = visible;
            enabled = state == FusionRingState.Filled; // 채운 고리만 움직인다
            if (!visible) return;

            bool filled = state == FusionRingState.Filled;
            _line.widthMultiplier = filled ? _filledWidth : _emptyWidth;
            Color c = filled ? _filledColor : _emptyColor;
            _line.startColor = c;
            _line.endColor = c;
            transform.localScale = Vector3.one;
            transform.rotation = Quaternion.identity;
        }

        private void Update()
        {
            float scale = 1f + _pulse * Mathf.Sin(Time.time * _pulseSpeed);
            transform.localScale = new Vector3(scale, 1f, scale);
            transform.Rotate(0f, _spinSpeed * Time.deltaTime, 0f, Space.World);
        }

        // 바닥과 평행한 원 (로컬 XZ)
        private void BuildCircle(float radius)
        {
            for (int i = 0; i < _segments; i++)
            {
                float a = i * Mathf.PI * 2f / _segments;
                _line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }
    }
}
