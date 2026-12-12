using Game.Level;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>보석 엔진 수치 (기획서 6장 "엔진"). 행성 순서 = 엔진 칸 순서 (Y1, Y2, Y3).</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Ship/Engine Settings", fileName = "EngineSettings")]
    public sealed class EngineSettings : ScriptableObject
    {
        [Tooltip("행성 순서대로. 각 행성의 보석 종류는 PlanetData.GemItem")]
        [SerializeField] private PlanetData[] _planets;
        [Tooltip("행성 하나를 채우는 보석 수 (= 100%)")]
        [SerializeField, Min(1)] private int _gemsPerPlanet = 100;
        [Tooltip("E를 누르고 있을 때 초당 들어가는 개수")]
        [SerializeField, Min(0.1f)] private float _gemsPerSecond = 10f;
        [Tooltip("엔진 앞에서 E가 먹는 거리 (m, XZ, 엔진 중심부터)")]
        [SerializeField, Min(0.1f)] private float _range = 3f;
        [Tooltip("서버 검증 여유 (m)")]
        [SerializeField, Min(0f)] private float _serverTolerance = 0.5f;

        [Header("출발 (다음 행성으로)")]
        [Tooltip("가득 찬 엔진에서 E를 이만큼 누르고 있으면 출발 (초)")]
        [SerializeField, Min(0f)] private float _launchHoldSeconds = 1.5f;
        [Tooltip("출발 예고 (초)")]
        [SerializeField, Min(0f)] private float _countdownSeconds = 3f;
        [Tooltip("로딩이 빨라도 이만큼은 비행 화면을 보여 준다 (초)")]
        [SerializeField, Min(0f)] private float _minFlySeconds = 1.5f;

        public int PlanetCount => _planets.Length;
        public PlanetData GetPlanet(int index) => index >= 0 && index < _planets.Length ? _planets[index] : null;
        public int GemsPerPlanet => _gemsPerPlanet;
        public float GemsPerSecond => _gemsPerSecond;
        public float LaunchHoldSeconds => _launchHoldSeconds;
        public float CountdownSeconds => _countdownSeconds;
        public float MinFlySeconds => _minFlySeconds;
        public float Range => _range;
        public float ServerRange => _range + _serverTolerance;
    }
}
