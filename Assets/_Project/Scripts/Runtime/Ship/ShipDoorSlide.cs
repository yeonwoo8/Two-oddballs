using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 우주선 문짝 두 장을 옆으로 밀어 연다/닫는다. 표시 전용.
    /// 여는 방향은 문짝 이름(L/R)이 아니라 문틀 중심에서 본 실제 위치로 정한다
    /// (FBX 임포트에서 좌우가 뒤집혀 Door_L이 +X에 있다).
    /// 누가 나갈 수 있는지는 서버가 정한다. 이 컴포넌트는 그 결과를 받아 각자 화면에서만 움직인다.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class ShipDoorSlide : MonoBehaviour
    {
        [Tooltip("문틀. 문짝은 이 오브젝트의 right 축을 따라 바깥쪽으로 밀린다.")]
        [SerializeField] private Transform _frame;
        [SerializeField] private Transform[] _leaves;
        [SerializeField, Min(0f)] private float _openDistance = 0.9f;
        [SerializeField, Min(0.01f)] private float _openSeconds = 0.35f;

        private Vector3[] _closedLocal;
        private Vector3[] _openLocal;
        private float _t;      // 0 = 닫힘, 1 = 열림
        private float _target;

        /// <summary>지금 열려 있거나 열리는 중인가.</summary>
        public bool IsOpen => _target > 0.5f;

        private void Awake()
        {
            Init();
            enabled = false; // 움직일 때만 Update
        }

        private void Init()
        {
            if (_closedLocal != null) return; // 이미 닫힘/열림 위치를 잡았다 (SetOpenImmediate가 먼저 불린 경우)
            _closedLocal = new Vector3[_leaves.Length];
            _openLocal = new Vector3[_leaves.Length];
            Vector3 axis = _frame.right;
            for (int i = 0; i < _leaves.Length; i++)
            {
                Transform leaf = _leaves[i];
                float side = Mathf.Sign(Vector3.Dot(leaf.position - _frame.position, axis));
                Vector3 worldOpen = leaf.position + axis * (side * _openDistance);
                _closedLocal[i] = leaf.localPosition;
                _openLocal[i] = leaf.parent != null ? leaf.parent.InverseTransformPoint(worldOpen) : worldOpen;
            }
        }

        /// <summary>애니메이션으로 열거나 닫는다.</summary>
        public void SetOpen(bool open)
        {
            _target = open ? 1f : 0f;
            enabled = !Mathf.Approximately(_t, _target);
        }

        /// <summary>애니메이션 없이 바로 열거나 닫는다 (씬 로드, 테스트).</summary>
        public void SetOpenImmediate(bool open)
        {
            Init();
            _target = _t = open ? 1f : 0f;
            Apply();
            enabled = false;
        }

        private void Update()
        {
            _t = Mathf.MoveTowards(_t, _target, Time.deltaTime / _openSeconds);
            Apply();
            if (Mathf.Approximately(_t, _target)) enabled = false;
        }

        private void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, _t);
            for (int i = 0; i < _leaves.Length; i++)
                _leaves[i].localPosition = Vector3.LerpUnclamped(_closedLocal[i], _openLocal[i], eased);
        }

#if UNITY_EDITOR
        [ContextMenu("Toggle (Play Mode)")]
        private void DebugToggle() => SetOpen(!IsOpen);
#endif
    }
}
