using Game.Combat;
using Game.Player;
using Game.Ship;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가운데 위 행성 보석 게이지: 엔진에 넣은 만큼(채움) + 내가 들고 있는 만큼(빗금, "+24").
    /// 빗금은 아직 확정이 아니다 → 죽으면 사라지고, 돌아가 넣으면 채움으로 바뀐다.
    /// 게이지(<see cref="ShipEngine"/>)는 두 사람 공용, 빗금은 내 것만. 값이 바뀐 때만 글자를 만든다.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class GemGaugeView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [Tooltip("엔진에 넣은 만큼 (앵커로 길이를 바꾼다)")]
        [SerializeField] private RectTransform _fill;
        [Tooltip("내가 들고 있는 만큼 (채움 끝에서 이어진다)")]
        [SerializeField] private RectTransform _carried;
        [SerializeField] private RectTransform _carriedLabel;
        [SerializeField] private TMP_Text _carriedText;
        [Tooltip("지금 행성 보석 색으로 칠할 것들")]
        [SerializeField] private Graphic[] _gemTinted;
        [Tooltip("막대가 바뀐 값을 좇는 빠르기 (1초에 남은 차이의 몇 배)")]
        [SerializeField, Min(0.1f)] private float _smoothing = 8f;

        private ShipEngine _engine;
        private PlayerInventory _inventory;
        private int _shownPercent = -1, _shownCarried = -1, _shownPlanet = -1;
        private float _fillNow, _endNow, _fillTarget, _endTarget;
        private bool _snap = true;

        private void Awake() => _root.SetActive(false);

        private void Update()
        {
            // 엔진(Ship 씬)과 내 플레이어는 나중에 생기고, 나가면 사라진다
            ShipEngine engine = ShipEngine.Current;
            if (_inventory == null)
            {
                PlayerAvatar mine = PlayerAvatar.FindLocal();
                _inventory = mine != null ? mine.Inventory : null;
                _snap = true;
            }
            bool show = engine != null && engine.IsSpawned && _inventory != null;
            if (_root.activeSelf != show) _root.SetActive(show);
            if (!show)
            {
                _shownPlanet = -1;
                return;
            }

            ReadValues(engine);
            MoveBars();
        }

        private void ReadValues(ShipEngine engine)
        {
            if (engine.PlanetIndex != _shownPlanet)
            {
                _shownPlanet = engine.PlanetIndex;
                _snap = true; // 새 행성은 빈 막대에서
                ItemData gem = engine.CurrentPlanet != null ? engine.CurrentPlanet.GemItem : null;
                if (gem != null)
                    foreach (Graphic g in _gemTinted) g.color = new Color(gem.Color.r, gem.Color.g, gem.Color.b, g.color.a);
            }

            int gauge = engine.CurrentGauge;
            int carried = _inventory.CountSynced(engine.CurrentGemId);
            _fillTarget = GemGaugeRules.Filled(gauge, engine.Required);
            _endTarget = GemGaugeRules.WithCarried(gauge, carried, engine.Required);

            int percent = GemGaugeRules.Percent(gauge, engine.Required);
            if (percent != _shownPercent)
            {
                _shownPercent = percent;
                _title.SetText("PLANET PROGRESS {0}%", percent);
            }
            if (carried != _shownCarried)
            {
                _shownCarried = carried;
                _carriedLabel.gameObject.SetActive(carried > 0);
                _carriedText.SetText("+{0}", carried);
            }
        }

        private void MoveBars()
        {
            float t = _snap ? 1f : 1f - Mathf.Exp(-_smoothing * Time.deltaTime);
            _snap = false;
            _fillNow = Mathf.Lerp(_fillNow, _fillTarget, t);
            _endNow = Mathf.Lerp(_endNow, _endTarget, t);
            _fill.anchorMax = new Vector2(_fillNow, 1f);
            _carried.anchorMin = new Vector2(_fillNow, 0f);
            _carried.anchorMax = new Vector2(Mathf.Max(_fillNow, _endNow), 1f);
        }
    }
}
