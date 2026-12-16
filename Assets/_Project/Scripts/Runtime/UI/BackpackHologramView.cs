using Game.Combat;
using Game.Player;
using Game.Ship;
using TMPro;
using Unity.Mathematics;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 가방 홀로그램: 내 캐릭터에 마우스를 올리면 가방에서 패널이 떠서 들고 있는 것을 보여 준다 (보석 + 엔진 진행도, 골드).
    /// 보석 막대 = 엔진에 넣은 만큼(밝은 칸, 공용) + 지금 돌아가면 더해질 만큼(분홍 칸, 내 것).
    /// 캔버스는 Screen Space - Camera: 벽에 가리지 않으면서 패널을 돌리면 원근이 생긴다.
    /// 표시만 한다 (조준·사격은 그대로). 값이 바뀐 때만 글자를 만든다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class BackpackHologramView : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private HologramBeam _beam;
        [SerializeField] private RectTransform _lens;

        [Header("내용")]
        [SerializeField] private TMP_Text _planetText;
        [SerializeField] private TMP_Text _gemText;
        [SerializeField] private TMP_Text _engineText;
        [SerializeField] private RectTransform _fill;
        [Tooltip("넣은 것 + 들고 있는 것. 채움 뒤에 깔아 두 막대의 칸 무늬가 어긋나지 않는다")]
        [SerializeField] private RectTransform _carried;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private ItemData _goldItem;

        [Header("마우스를 올렸나")]
        [SerializeField] private float _characterHeight = 1.4f;
        [Tooltip("화면에서 캐릭터 키의 몇 배 안이면 올린 것으로 보나")]
        [SerializeField] private float _radiusPerHeight = 0.4f;
        [SerializeField] private float _openDelay = 0.12f;
        [SerializeField] private float _closeDelay = 0.25f;

        [Header("자리와 모양")]
        [Tooltip("빛이 나오는 곳 (캐릭터 기준, 등 쪽이 -Z)")]
        [SerializeField] private Vector3 _backpackOffset = new Vector3(0f, 0.75f, -0.4f);
        [SerializeField] private float _gap = 110f;
        [SerializeField] private float _margin = 24f;
        [SerializeField] private float _tiltDegrees = 14f;
        [SerializeField, Min(0.01f)] private float _revealSeconds = 0.16f;

        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform _canvasRect;
        private PlayerAvatar _avatar;
        private PlayerAim _aim;
        private Camera _camera;
        private HoverGate _gate;
        private float _reveal;
        private int _side = -1;
        private int _goldId = -1;
        private int _shownGem = -1, _shownGold = -1, _shownPlanet = -1, _shownNow = -1, _shownAfter = -1;

        private void Awake()
        {
            _canvasRect = (RectTransform)_canvas.transform;
            _canvas.enabled = false;
        }

        // 카메라가 움직인 뒤에 자리를 맞춘다
        private void LateUpdate()
        {
            if (!FindPlayer())
            {
                Hide();
                return;
            }

            bool wasOpen = _gate.IsOpen;
            if (CanShow()) _gate.Step(IsPointerOnMe(), Time.deltaTime, _openDelay, _closeDelay);
            else _gate.Close();

            _reveal = Mathf.MoveTowards(_reveal, _gate.IsOpen ? 1f : 0f, Time.deltaTime / _revealSeconds);
            bool visible = _reveal > 0f;
            if (_canvas.enabled != visible) _canvas.enabled = visible;
            if (!visible) return;

            Place(chooseSide: _gate.IsOpen && !wasOpen && _reveal < 0.5f);
            Refresh();
        }

        private bool FindPlayer()
        {
            if (_avatar == null)
            {
                _avatar = PlayerAvatar.FindLocal();
                if (_avatar == null) return false;
                _aim = _avatar.GetComponent<PlayerAim>();
                _goldId = _avatar.Inventory.Catalog.IdOf(_goldItem);
            }
            if (_camera == null)
            {
                _camera = Camera.main;
                _canvas.worldCamera = _camera;
            }
            return _camera != null;
        }

        private void Hide()
        {
            _gate.Close();
            _reveal = 0f;
            if (_canvas.enabled) _canvas.enabled = false;
        }

        private bool CanShow() => !_avatar.Health.IsDead && !PlayerEngineFeeder.LocalFocused;

        private bool IsPointerOnMe()
        {
            Vector3 foot = _avatar.transform.position;
            Vector3 footScreen = _camera.WorldToScreenPoint(foot);
            Vector3 headScreen = _camera.WorldToScreenPoint(foot + Vector3.up * _characterHeight);
            if (footScreen.z <= 0f || headScreen.z <= 0f) return false;
            return HologramRules.IsOver(_aim.PointerScreenPosition,
                new float2(footScreen.x, footScreen.y), new float2(headScreen.x, headScreen.y), _radiusPerHeight);
        }

        private void Place(bool chooseSide)
        {
            Vector2 source = ToCanvas(_avatar.transform.TransformPoint(_backpackOffset));
            Vector2 size = _panel.rect.size;
            Vector2 half = _canvasRect.rect.size * 0.5f;
            // 쪽은 열 때 한 번만 고른다 → 움직이는 동안 좌우로 튀지 않는다
            if (chooseSide) _side = HologramRules.Side(source.x, _gap, size.x, half.x, _margin);
            float2 center = HologramRules.Center(source, _side, _gap, size, half.y, _margin);

            float eased = 1f - (1f - _reveal) * (1f - _reveal);
            _group.alpha = eased;
            _panel.localScale = new Vector3(Mathf.Lerp(0.6f, 1f, eased), eased, 1f);
            _panel.localRotation = Quaternion.Euler(0f, _side * _tiltDegrees, 0f);
            _panel.anchoredPosition = Vector2.Lerp(source, center, eased);
            _lens.anchoredPosition = source;

            // 가방 쪽 변 (모서리 순서: 왼아래, 왼위, 오른위, 오른아래)
            _panel.GetWorldCorners(_corners);
            bool left = _side < 0;
            _beam.SetPoints(source, ToCanvas(_corners[left ? 2 : 1]), ToCanvas(_corners[left ? 3 : 0]));
        }

        private Vector2 ToCanvas(Vector3 world)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, _camera.WorldToScreenPoint(world), _camera, out Vector2 local);
            return local;
        }

        private void Refresh()
        {
            PlayerInventory inventory = _avatar.Inventory;
            int gold = inventory.CountSynced(_goldId);
            if (gold != _shownGold)
            {
                _shownGold = gold;
                _goldText.SetText("{0}", gold);
            }

            ShipEngine engine = ShipEngine.Current;
            if (engine == null || !engine.IsSpawned) return;
            if (engine.PlanetIndex != _shownPlanet)
            {
                _shownPlanet = engine.PlanetIndex;
                _planetText.SetText("PLANET " + (engine.CurrentPlanet != null ? engine.CurrentPlanet.DisplayName : "?"));
            }

            int gauge = engine.CurrentGauge;
            int gems = inventory.CountSynced(engine.CurrentGemId);
            if (gems != _shownGem)
            {
                _shownGem = gems;
                _gemText.SetText("{0}", gems);
            }
            _fill.anchorMax = new Vector2(GemGaugeRules.Filled(gauge, engine.Required), 1f);
            _carried.anchorMax = new Vector2(GemGaugeRules.WithCarried(gauge, gems, engine.Required), 1f);

            int now = GemGaugeRules.Percent(gauge, engine.Required);
            int after = GemGaugeRules.Percent(gauge + gems, engine.Required);
            if (now == _shownNow && after == _shownAfter) return;
            _shownNow = now;
            _shownAfter = after;
            if (after > now) _engineText.SetText("ENGINE {0}%  >  {1}%", now, after);
            else _engineText.SetText("ENGINE {0}%", now);
        }
    }
}
