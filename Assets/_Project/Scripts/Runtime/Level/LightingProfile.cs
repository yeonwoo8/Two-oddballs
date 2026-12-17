using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 한 장소의 조명 (해 색·세기·각도 + 환경광 3색). 행성 조명은 씬에 그대로 두고,
    /// 우주선처럼 같은 해를 받지만 다르게 보여야 하는 곳만 에셋으로 덮어쓴다 (<see cref="Game.Ship.ShipLighting"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Level/Lighting Profile", fileName = "LightingProfile")]
    public sealed class LightingProfile : ScriptableObject
    {
        [SerializeField] private Color _sunColor = Color.white;
        [SerializeField, Min(0f)] private float _sunIntensity = 1f;
        [Tooltip("해 회전 (오일러 각)")]
        [SerializeField] private Vector3 _sunAngles = new Vector3(50f, 330f, 0f);

        [Header("환경광 (Trilight)")]
        [SerializeField] private Color _ambientSky = Color.gray;
        [SerializeField] private Color _ambientEquator = Color.gray;
        [SerializeField] private Color _ambientGround = Color.black;

        /// <summary>해(없으면 건너뜀)와 환경광에 이 값을 넣는다. 실행: 로컬.</summary>
        public void Apply(Light sun)
        {
            if (sun != null)
            {
                sun.color = _sunColor;
                sun.intensity = _sunIntensity;
                sun.transform.rotation = Quaternion.Euler(_sunAngles);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = _ambientSky;
            RenderSettings.ambientEquatorColor = _ambientEquator;
            RenderSettings.ambientGroundColor = _ambientGround;
        }
    }
}
