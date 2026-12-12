using System.Collections.Generic;
using Game.Player;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Level
{
    /// <summary>
    /// 돔 행성 시제품: 플레이 중 숫자 키로 곡률을 바꿔 걸어 보고 고르기 위한 것 (Y1_Dome 씬 전용, 정식 코드 아님).
    /// 평평하게 만든 씬의 물건들을 시작할 때 돔 위로 올린다. 곡률이 정해지면 씬에 직접 굽고 이 컴포넌트는 지운다.
    /// 곡률 변경은 동기화하지 않으므로 혼자(호스트) 확인용이다. 탄·조준선은 아직 땅을 따라 휘지 않는다 (다음 단계).
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class DomePrototype : MonoBehaviour
    {
        [Tooltip("숫자 키 1, 2, 3… 순서의 곡률 반지름 (m). 0 = 평평")]
        [SerializeField] private float[] _radii = { 80f, 60f, 45f, 0f };
        [SerializeField, Min(0)] private int _startIndex = 1;
        [SerializeField, Min(1f)] private float _walkRadius = 30f;
        [Header("몸통")]
        [SerializeField, Min(0.1f)] private float _shoulder = 12f;
        [SerializeField, Min(0.1f)] private float _depthRatio = 0.75f;
        [SerializeField] private MeshFilter _top;
        [SerializeField] private MeshCollider _topCollider;
        [SerializeField] private MeshFilter _body;
        [SerializeField] private LineRenderer _rim;
        [Header("돔 위로 올릴 것")]
        [Tooltip("경사에 맞춰 기울인다 (소품, 광맥, 우주선)")]
        [SerializeField] private Transform[] _tilted;
        [Tooltip("높이만 맞춘다 (착륙 지점, 경계)")]
        [SerializeField] private Transform[] _lifted;
        [Tooltip("똑바로 세우고 아래를 땅속까지 늘인다 (탄 장애물 상자)")]
        [SerializeField] private Transform[] _boxes;
        [Tooltip("기울어진 부모 밑에서도 똑바로 있어야 하는 탄 장애물")]
        [SerializeField] private Transform _boltBlocker;

        private struct Pose { public Vector3 Position; public Quaternion Rotation; public Vector3 Scale; }

        private readonly Dictionary<Transform, Pose> _flat = new Dictionary<Transform, Pose>();
        private int _index = -1;

        public PlanetSurface Surface { get; private set; }

        private void Awake()
        {
            Remember(_tilted);
            Remember(_lifted);
            Remember(_boxes);
            Apply(Mathf.Clamp(_startIndex, 0, _radii.Length - 1));
        }

        private void Remember(Transform[] items)
        {
            foreach (Transform t in items)
                _flat[t] = new Pose { Position = t.position, Rotation = t.rotation, Scale = t.localScale };
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            for (int i = 0; i < _radii.Length; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) Apply(i);
        }

        /// <summary>곡률을 바꾸고 땅·물건·내 캐릭터 높이를 다시 맞춘다.</summary>
        public void Apply(int index)
        {
            if (index == _index) return;
            _index = index;
            Surface = new PlanetSurface(_radii[index], _walkRadius);

            Destroy(_top.sharedMesh);
            Destroy(_body.sharedMesh);
            _top.sharedMesh = PlanetDomeMesh.BuildTop(Surface);
            _topCollider.sharedMesh = _top.sharedMesh;
            _body.sharedMesh = PlanetDomeMesh.BuildBody(Surface, _shoulder, _depthRatio);
            DrawRim();

            foreach (Transform t in _tilted)
            {
                Pose p = _flat[t];
                t.SetPositionAndRotation(OnSurface(p.Position),
                    Quaternion.FromToRotation(Vector3.up, Surface.NormalAt(XZ(p.Position))) * p.Rotation);
            }
            foreach (Transform t in _lifted) t.position = OnSurface(_flat[t].Position);
            foreach (Transform t in _boxes) PlaceBox(t, _flat[t]);
            if (_boltBlocker != null) _boltBlocker.rotation = Quaternion.identity;
            Physics.SyncTransforms();
            MoveLocalPlayer();
        }

        // 윗면 높이는 그대로 두고, 네 모서리 중 가장 낮은 땅 밑까지 상자를 늘인다 (내리막 쪽이 뜨지 않게)
        private void PlaceBox(Transform t, Pose p)
        {
            float top = p.Position.y + p.Scale.y * 0.5f + Surface.HeightAt(XZ(p.Position));
            float2 c = XZ(p.Position);
            float2 h = new float2(p.Scale.x, p.Scale.z) * 0.5f;
            float low = math.min(
                math.min(Surface.HeightAt(c + h), Surface.HeightAt(c - h)),
                math.min(Surface.HeightAt(c + new float2(h.x, -h.y)), Surface.HeightAt(c + new float2(-h.x, h.y))));
            t.localScale = new Vector3(p.Scale.x, top - low, p.Scale.z);
            t.position = new Vector3(p.Position.x, (top + low) * 0.5f, p.Position.z);
        }

        private void DrawRim()
        {
            const int n = 96;
            _rim.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                math.sincos(2f * math.PI * i / n, out float sin, out float cos);
                var xz = new float2(cos, sin) * _walkRadius;
                _rim.SetPosition(i, new Vector3(xz.x, Surface.HeightAt(xz) + 0.05f, xz.y));
            }
        }

        private void MoveLocalPlayer()
        {
            foreach (PlayerAvatar a in PlayerAvatar.All)
            {
                if (!a.IsOwner || a.Location.Place != PlayerPlace.OnPlanet) continue;
                Vector3 p = a.transform.position;
                a.Movement.Warp(new Vector3(p.x, Surface.HeightAt(XZ(p)) + 0.05f, p.z), a.transform.rotation);
            }
        }

        private Vector3 OnSurface(Vector3 flat) => new Vector3(flat.x, flat.y + Surface.HeightAt(XZ(flat)), flat.z);
        private static float2 XZ(Vector3 v) => new float2(v.x, v.z);

        private void OnDestroy()
        {
            Destroy(_top.sharedMesh);
            Destroy(_body.sharedMesh);
        }

        // 시제품 안내 (정식 HUD 아님)
        private void OnGUI()
        {
            string now = Surface.IsFlat ? "flat" : $"R {Surface.CurvatureRadius:0} m, edge {Surface.EdgeSlopeDegrees:0} deg";
            GUI.Box(new Rect(10f, 10f, 330f, 50f), $"Dome prototype: {now}\n[1] R80  [2] R60  [3] R45  [4] flat");
        }
    }
}
