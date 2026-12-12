using Game.Level;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 돌진 예고와 동작. 준비가 시작되면 돌진할 길을 바닥에 띠로 깔고, 출발 시각에 맞춰 끝까지 차오르게 한다.
    /// 가슴 코어는 준비하는 동안 커진다. 돌진은 걷기 동작을 빠르게, 기절은 따로 상태로.
    /// 띠는 땅을 따라 휘는 메시 하나를 다시 쓴다 (할당 없음).
    /// 실행: 모두, 로컬. 준비·돌진·기절 중에만 Update.
    /// </summary>
    [RequireComponent(typeof(EnemyCharge))]
    public sealed class EnemyChargeView : MonoBehaviour
    {
        private static readonly int WindupHash = Animator.StringToHash("Windup");
        private static readonly int StunnedHash = Animator.StringToHash("Stunned");
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");

        private const int Rows = 33;

        [SerializeField] private Animator _animator;
        [Tooltip("준비 중 커지는 뼈 (젬브루트 Core)")]
        [SerializeField] private Transform _core;
        [SerializeField, Min(1f)] private float _coreScale = 1.8f;
        [Tooltip("돌진 중 걷기 동작 배속")]
        [SerializeField, Min(0.1f)] private float _chargeAnimationSpeed = 2.5f;
        [Header("바닥 예고")]
        [SerializeField] private MeshFilter _pathMesh;
        [Tooltip("띠 폭 (m). 몸 지름 정도")]
        [SerializeField, Min(0.1f)] private float _width = 2f;
        [SerializeField, Min(0f)] private float _heightAboveGround = 0.06f;
        [SerializeField] private Color _pathColor = new Color(1f, 0.35f, 0.3f, 0.25f);
        [SerializeField] private Color _filledColor = new Color(1f, 0.3f, 0.2f, 0.7f);

        private EnemyCharge _charge;
        private Mesh _mesh;
        private readonly Vector3[] _vertices = new Vector3[Rows * 2];
        private readonly Color[] _colors = new Color[Rows * 2];
        private double _windupStart;
        private double _chargeAt;
        private double _stunUntil;
        private ChargePhase _shown;

        private void Awake()
        {
            _charge = GetComponent<EnemyCharge>();
            _charge.WindupStarted += HandleWindup;
            _charge.Stunned += HandleStunned;
            _charge.Ended += HandleEnded;
            BuildMesh();
            _pathMesh.gameObject.SetActive(false);
            enabled = false;
        }

        private void OnDestroy()
        {
            _charge.WindupStarted -= HandleWindup;
            _charge.Stunned -= HandleStunned;
            _charge.Ended -= HandleEnded;
            Destroy(_mesh);
        }

        private void HandleWindup(ChargePath path, double chargeAt)
        {
            _windupStart = Now();
            _chargeAt = chargeAt;
            LayPath(path);
            Show(ChargePhase.Windup);
        }

        private void HandleStunned(double until)
        {
            _stunUntil = until;
            Show(ChargePhase.Stunned);
        }

        private void HandleEnded() => Show(ChargePhase.Ready);

        private void Show(ChargePhase phase)
        {
            _shown = phase;
            _animator.SetBool(WindupHash, phase == ChargePhase.Windup);
            _animator.SetBool(StunnedHash, phase == ChargePhase.Stunned);
            _animator.SetFloat(MoveSpeedHash, phase == ChargePhase.Charging ? _chargeAnimationSpeed : 1f);
            _pathMesh.gameObject.SetActive(phase == ChargePhase.Windup || phase == ChargePhase.Charging);
            enabled = phase != ChargePhase.Ready;
        }

        private void Update()
        {
            double now = Now();
            if (_shown == ChargePhase.Windup)
            {
                if (now >= _chargeAt) Show(ChargePhase.Charging);
                FillPath(Progress(now));
            }
            else if (_shown == ChargePhase.Stunned && now >= _stunUntil) Show(ChargePhase.Ready);
        }

        // 몸은 움직여도 띠는 땅에 그대로, 코어 크기는 Animator가 뼈를 쓴 뒤에
        private void LateUpdate()
        {
            _pathMesh.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (_shown == ChargePhase.Windup) _core.localScale = Vector3.one * Mathf.Lerp(1f, _coreScale, Progress(Now()));
            else if (_shown == ChargePhase.Charging) _core.localScale = Vector3.one * _coreScale;
            else _core.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            if (_core != null) _core.localScale = Vector3.one;
        }

        private float Progress(double now) => Mathf.Clamp01((float)((now - _windupStart) / math.max(0.01, _chargeAt - _windupStart)));

        private static double Now() => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.Time : Time.timeAsDouble;

        private void LayPath(in ChargePath path)
        {
            float2 side = new float2(-path.Direction.y, path.Direction.x) * (_width * 0.5f);
            for (int i = 0; i < Rows; i++)
            {
                float2 p = path.PointAt(path.Length * i / (Rows - 1));
                _vertices[i * 2] = PlanetGround.PointAbove(p + side, _heightAboveGround);
                _vertices[i * 2 + 1] = PlanetGround.PointAbove(p - side, _heightAboveGround);
            }
            _mesh.SetVertices(_vertices);
            _mesh.RecalculateBounds();
            FillPath(0f);
        }

        private void FillPath(float progress)
        {
            float filledRows = progress * (Rows - 1);
            for (int i = 0; i < Rows; i++)
                _colors[i * 2] = _colors[i * 2 + 1] = Color.Lerp(_pathColor, _filledColor, filledRows - i);
            _mesh.SetColors(_colors);
        }

        private void BuildMesh()
        {
            var triangles = new int[(Rows - 1) * 6];
            for (int i = 0, t = 0; i < Rows - 1; i++)
            {
                int a = i * 2;
                triangles[t++] = a; triangles[t++] = a + 2; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = a + 2; triangles[t++] = a + 3;
            }
            _mesh = new Mesh { name = "ChargePath" };
            _mesh.MarkDynamic();
            _mesh.SetVertices(_vertices);
            _mesh.SetTriangles(triangles, 0);
            _pathMesh.sharedMesh = _mesh;
        }
    }
}
