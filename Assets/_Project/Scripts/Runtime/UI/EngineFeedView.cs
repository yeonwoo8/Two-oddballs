using Game.Player;
using Game.Ship;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 엔진 줌 화면 HUD: 지금 행성 칸 "37 / 100", 내가 가진 보석 수, 조작 안내, 가득 차면 출발 가능 표시.
    /// 줌 중일 때만 보이고, 글자는 값이 바뀐 프레임에만 다시 만든다.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class EngineFeedView : MonoBehaviour
    {
        private const float HoldGrow = 0.25f; // 출발을 끝까지 눌렀을 때 글자가 커지는 비율

        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _gauge;
        [SerializeField] private TMP_Text _hint;
        [Tooltip("가득 찼을 때 보이는 줄")]
        [SerializeField] private TMP_Text _launch;

        private PlayerAvatar _local;
        private PlayerEngineFeeder _localFeeder;
        private int _shownGauge = -1, _shownHave = -1, _shownPlanet = -1;
        private LaunchResult? _shownLaunch;

        private void Awake()
        {
            _root.SetActive(false);
            enabled = false;
            PlayerEngineFeeder.LocalFocusChanged += HandleFocusChanged;
        }

        private void OnDestroy() => PlayerEngineFeeder.LocalFocusChanged -= HandleFocusChanged;

        private void HandleFocusChanged(bool focused)
        {
            _root.SetActive(focused);
            enabled = focused; // 줌 중에만 갱신
            _shownGauge = _shownHave = _shownPlanet = -1;
            _shownLaunch = null;
        }

        private void Update()
        {
            ShipEngine engine = ShipEngine.Current;
            if (engine == null || !engine.IsSpawned) return;
            if (_local == null)
            {
                _local = FindLocal();
                if (_local == null) return;
                _localFeeder = _local.GetComponent<PlayerEngineFeeder>();
            }

            int planet = engine.PlanetIndex;
            int gauge = engine.CurrentGauge;
            int gemId = engine.CurrentGemId;
            int have = gemId >= 0 ? _local.Inventory.CountSynced(gemId) : 0;
            LaunchResult launch = PlanetTravel.Current != null ? PlanetTravel.Current.CheckLaunch() : LaunchResult.GaugeNotFull;
            bool full = engine.IsCurrentFull;

            if (planet != _shownPlanet)
            {
                _shownPlanet = planet;
                string name = engine.CurrentPlanet != null ? engine.CurrentPlanet.DisplayName : "?";
                _title.text = $"Gem engine  -  {name}";
            }
            if (gauge != _shownGauge)
            {
                _shownGauge = gauge;
                _gauge.text = $"{gauge} / {engine.Required}";
            }
            if (have != _shownHave || launch != _shownLaunch)
            {
                _shownHave = have;
                _hint.text = full ? "Move / Esc: back" : have > 0 ? $"Hold E: insert gems  ({have} in bag)\nMove / Esc: back" : "No gems for this slot\nMove / Esc: back";
            }
            if (launch != _shownLaunch)
            {
                _shownLaunch = launch;
                _launch.gameObject.SetActive(full);
                _launch.text = LaunchText(launch, engine);
            }
            _launch.transform.localScale = Vector3.one * (1f + HoldGrow * _localFeeder.LaunchHoldProgress); // 누르는 만큼 커진다
        }

        private static string LaunchText(LaunchResult launch, ShipEngine engine)
        {
            switch (launch)
            {
                case LaunchResult.Ok: return $"Hold E: launch to {engine.NextPlanet.DisplayName}";
                case LaunchResult.NotAllAboard: return "Engine full - launch when both are aboard";
                case LaunchResult.NoNextPlanet: return "Engine full - no more planets yet";
                default: return "";
            }
        }

        private static PlayerAvatar FindLocal()
        {
            var all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].IsOwner) return all[i];
            return null;
        }
    }
}
