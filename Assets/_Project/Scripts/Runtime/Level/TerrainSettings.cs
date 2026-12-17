using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 행성 땅의 기복 수치 (행성마다 에셋 하나). <see cref="Shape"/>를 <see cref="PlanetSurface"/>에 넣어 쓴다.
    /// 값을 바꾸면 땅 메시와 NavMesh를 다시 구워야 한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Level/Terrain Settings", fileName = "TerrainSettings")]
    public sealed class TerrainSettings : ScriptableObject
    {
        [Tooltip("언덕 높이 (m, ±). 높으면 쿼터뷰에서 언덕 뒤 적이 가려진다")]
        [SerializeField, Min(0f)] private float _amplitude = 0.6f;
        [Tooltip("언덕 하나의 폭 (m). 클수록 완만하다")]
        [SerializeField, Min(1f)] private float _wavelength = 20f;
        [Tooltip("저폴리 삼각형 크기 (m). 클수록 면이 크고 각지다. 0 = 매끈함")]
        [SerializeField, Min(0f)] private float _cell = 3f;
        [Tooltip("격자점마다 더하는 잔 울퉁불퉁함 (m, ±). 이웃 면의 명암이 달라져 저폴리 면이 보인다")]
        [SerializeField, Min(0f)] private float _bump = 0.2f;
        [Tooltip("격자점을 XZ로 흔드는 정도 (칸 크기의 ±비율). 격자 줄무늬를 없앤다. 0.25 이상은 삼각형이 뒤집혀 막아 둠")]
        [SerializeField, Range(0f, 0.24f)] private float _jitter = 0.22f;
        [Tooltip("같은 시드면 같은 언덕")]
        [SerializeField] private int _seed = 1;

        [Header("평지 (Y1 착륙 지점, Y2 중앙)")]
        [Tooltip("평지의 중심 (월드 X, Z)")]
        [SerializeField] private Vector2 _flatCenter;
        [Tooltip("이 반경 안은 평지 (m). 0 = 평지 없음")]
        [SerializeField, Min(0f)] private float _flatCenterRadius;
        [Tooltip("평지에서 언덕으로 넘어가는 거리 (m)")]
        [SerializeField, Min(0f)] private float _flatBlend = 6f;

        [Header("가장자리")]
        [Tooltip("언덕이 사라지며 내려가는 폭 (m)")]
        [SerializeField, Min(0f)] private float _edgeWidth = 5f;
        [Tooltip("가장자리 끝이 가운데보다 낮은 정도 (m). 언덕이 사라지는 경사와 더해지므로 크면 못 걷는다 (±1.5 m 언덕이면 1 m까지)")]
        [SerializeField, Min(0f)] private float _edgeDrop = 1f;

        [Header("땅 색 (삼각형마다 한 색)")]
        [SerializeField] private Color _light = new Color(0.953f, 0.718f, 0.604f); // #F3B79A 연살구
        [SerializeField] private Color _base = new Color(0.894f, 0.584f, 0.525f);  // #E49586 파스텔 코랄
        [SerializeField] private Color _dark = new Color(0.788f, 0.478f, 0.510f);  // #C97A82 로즈·테라코타
        [Tooltip("색 패치 하나의 대략 크기 (m)")]
        [SerializeField, Min(1f)] private float _patchSize = 12f;

        /// <summary>색 패치 크기 (m).</summary>
        public float PatchSize => _patchSize;

        /// <summary>톤(0 어두움 ~ 1 밝음, <see cref="GroundTone"/>) → 색. 세 색 사이는 좁게 섞어 패치 경계가 보이게.</summary>
        public Color ToneColor(float tone)
        {
            Color c = Color.Lerp(_dark, _base, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0.45f, tone)));
            return Color.Lerp(c, _light, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.60f, 0.72f, tone)));
        }

        /// <summary>순수 로직에 넘길 설정값.</summary>
        public TerrainShape Shape =>
            new TerrainShape(_amplitude, _wavelength, _seed, _flatCenterRadius, _flatBlend, _edgeWidth, _edgeDrop,
                new Unity.Mathematics.float2(_flatCenter.x, _flatCenter.y), _cell, _bump, _jitter);
    }
}
