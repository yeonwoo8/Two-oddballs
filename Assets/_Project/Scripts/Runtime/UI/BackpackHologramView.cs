using Game.Combat;
using Game.Player;
using Game.Ship;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 가방 홀로그램: Tab을 누르면 가방 렌즈가 켜지고, 누르고 있으면 패널이 펼쳐져 들고 있는 것을 보여 준다.
    /// 보석 막대 = 엔진에 넣은 만큼(밝은 칸, 공용) + 지금 돌아가면 더해질 만큼(분홍 칸, 내 것).
    /// 캔버스는 Screen Space - Camera: 벽에 가리지 않으면서 패널을 돌리면 원근이 생긴다.
    /// 아이템을 클릭하면 바닥에 떨어뜨린다 (<see cref="PlayerDropper"/>). 패널 밖에서는 이동·조준·사격이 그대로다.
    /// 값이 바뀐 때만 글자를 만든다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class BackpackHologramView : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas;
        [Tooltip("패널만 (렌즈 빛은 패널보다 먼저 켜진다)")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private HologramBeam _beam;
        [SerializeField] private RectTransform _lens;

        [Header("내용")]
        [SerializeField] private TMP_Text _capacityText;
        [Tooltip("가방 표시등과 같은 색")]
        [SerializeField] private Image _capacityDot;
        [SerializeField] private BackpackSettings _bag;
        [SerializeField] private TMP_Text _gemText;
        [SerializeField] private TMP_Text _engineText;
        [SerializeField] private RectTransform _fill;
        [Tooltip("넣은 것 + 들고 있는 것. 채움 뒤에 깔아 두 막대의 칸 무늬가 어긋나지 않는다")]
        [SerializeField] private RectTransform _carried;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private ItemData _goldItem;
        [Tooltip("나머지 아이템 칸. 가진 것만 앞에서부터 채운다")]
        [SerializeField] private ItemSlotView[] _slots;
        [SerializeField] private ItemDropButton _gemDrop;
        [SerializeField] private ItemDropButton _goldDrop;
        [Tooltip("행성에서만 떨어뜨릴 수 있다 → 우주선 안에서는 안내를 숨긴다")]
        [SerializeField] private GameObject _dropHint;

        [Header("입력")]
        [Tooltip("가방 버튼 (Player/Backpack, Tab)")]
        [SerializeField] private InputActionReference _openAction;
        [Tooltip("렌즈가 켜지고 패널이 펼쳐지기까지 (초)")]
        [SerializeField] private float _openDelay = 0.15f;

        [Header("자리와 모양")]
        [SerializeField] private float _gap = 110f;
        [SerializeField] private float _margin = 24f;
        [SerializeField] private float _tiltDegrees = 14f;
        [SerializeField, Min(0.01f)] private float _revealSeconds = 0.16f;

        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform _canvasRect;
        private PlayerAvatar _avatar;
        private BackpackGearView _gear;
        private PlayerDropper _dropper;
        private Camera _camera;
        private HoldGate _gate;
        private bool _lit, _wasOpen;
        private float _reveal;
        private int _side = -1;
        private int _goldId = -1;
        private int[] _counts; // 지금 칸에 보이는 개수 (아이템 번호별)
        private int[] _slotIds;
        private int _slotGemId = -2;
        private int _shownGem = -1, _shownGold = -1, _shownLimit = -1, _shownNow = -1, _shownAfter = -1;

        private void Awake()
        {
            _canvasRect = (RectTransform)_canvas.transform;
            _canvas.enabled = false;
            Listen(_gemDrop);
            Listen(_goldDrop);
            foreach (ItemSlotView slot in _slots) Listen(slot.Drop);
        }

        private void Listen(ItemDropButton button)
        {
            button.Pressed += HandleDrop;
            button.HeldChanged += HandleHeld;
        }

        private void HandleDrop(int itemId)
        {
            if (_dropper != null) _dropper.RequestDrop(itemId);
        }

        private void HandleHeld(bool held)
        {
            if (_dropper != null) _dropper.BlocksFire = held;
        }

        private void OnEnable() => _openAction.action.Enable();

        // 카메라가 움직인 뒤에 자리를 맞춘다
        private void LateUpdate()
        {
            if (!FindPlayer())
            {
                Hide();
                return;
            }

            bool holding = CanShow() && _openAction.action.IsPressed();
            bool open = _gate.Step(holding, Time.deltaTime, _openDelay);
            bool opening = open && !_wasOpen;
            _wasOpen = open;

            _reveal = Mathf.MoveTowards(_reveal, open ? 1f : 0f, Time.deltaTime / _revealSeconds);
            bool visible = holding || _reveal > 0f; // 렌즈는 누르는 즉시, 패널은 조금 뒤
            SetLit(visible);
            if (!visible) return;
            if (_group.blocksRaycasts != open) _group.blocksRaycasts = open; // 접히는 동안에는 클릭을 막지 않는다

            Place(chooseSide: opening && _reveal < 0.5f);
            Refresh();
        }

        private bool FindPlayer()
        {
            if (_avatar == null)
            {
                _avatar = PlayerAvatar.FindLocal();
                if (_avatar == null) return false;
                ItemCatalog catalog = _avatar.Inventory.Catalog;
                _goldId = catalog.IdOf(_goldItem);
                _dropper = _avatar.GetComponent<PlayerDropper>();
                _counts = new int[catalog.Count];
                _slotIds = new int[_slots.Length];
                _slotGemId = -2; // 처음 한 번은 꼭 그린다
            }
            if (_camera == null)
            {
                _camera = Camera.main;
                _canvas.worldCamera = _camera;
            }
            if (_gear == null) _gear = _avatar.GetComponentInChildren<BackpackGearView>(); // 스킨이 바뀌면 다시
            return _camera != null && _gear != null;
        }

        private void Hide()
        {
            _gate = default;
            _wasOpen = false;
            _reveal = 0f;
            SetLit(false);
        }

        private void SetLit(bool lit)
        {
            if (_lit == lit) return;
            _lit = lit;
            _canvas.enabled = lit;
            if (_gear != null) _gear.SetProjector(lit);
        }

        private bool CanShow() => !_avatar.Health.IsDead && !PlayerEngineFeeder.LocalFocused && !PlayerShopper.LocalOpen;

        private void Place(bool chooseSide)
        {
            Vector2 source = ToCanvas(_gear.LensPosition);
            Vector2 size = _panel.rect.size;
            Vector2 half = _canvasRect.rect.size * 0.5f;
            // 쪽은 열 때 한 번만 고른다 → 움직이는 동안 좌우로 튀지 않는다
            if (chooseSide) _side = HologramRules.Side(source.x, _gap, size.x, half.x, _margin);
            float2 center = HologramRules.Center(source, _side, _gap, size, half.y, _margin);

            float eased = 1f - (1f - _reveal) * (1f - _reveal);
            _group.alpha = eased;
            _beam.canvasRenderer.SetAlpha(eased);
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
            bool canDrop = _dropper.CanDrop;
            if (_dropHint.activeSelf != canDrop) _dropHint.SetActive(canDrop);

            PlayerInventory inventory = _avatar.Inventory;
            int gold = inventory.CountSynced(_goldId);
            if (gold != _shownGold)
            {
                _shownGold = gold;
                _goldText.SetText("{0}", gold);
                _goldDrop.ItemId = gold > 0 ? _goldId : -1;
            }

            ShipEngine engine = ShipEngine.Current;
            if (engine == null || !engine.IsSpawned) return;
            RefreshSlots(inventory, engine.CurrentGemId);

            int gauge = engine.CurrentGauge;
            int gems = inventory.CountSynced(engine.CurrentGemId);
            int limit = inventory.LimitOf(engine.CurrentGemId);
            if (gems != _shownGem || limit != _shownLimit)
            {
                _shownGem = gems;
                _shownLimit = limit;
                _gemText.SetText("{0}", gems);
                _capacityText.SetText("CAPACITY {0} / {1}", gems, limit);
                _capacityDot.color = _bag.ColorOf(_bag.Level(gems, limit));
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

        // 개수나 행성이 바뀐 때만 다시 채운다 (지난 행성 보석은 여기 칸에 보인다)
        private void RefreshSlots(PlayerInventory inventory, int gemId)
        {
            bool changed = gemId != _slotGemId;
            for (int i = 0; i < _counts.Length; i++)
            {
                int count = inventory.CountSynced(i);
                if (count == _counts[i]) continue;
                _counts[i] = count;
                changed = true;
            }
            if (!changed) return;
            _slotGemId = gemId;
            _gemDrop.ItemId = gemId >= 0 && _counts[gemId] > 0 ? gemId : -1;

            HologramRules.FillSlots(_counts, _goldId, gemId, _slotIds);
            for (int i = 0; i < _slots.Length; i++)
            {
                int id = _slotIds[i];
                _slots[i].Show(id, inventory.Catalog.Get(id), id >= 0 ? _counts[id] : 0);
            }
        }
    }
}
