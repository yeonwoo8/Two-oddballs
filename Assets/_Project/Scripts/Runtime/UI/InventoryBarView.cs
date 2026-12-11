using Game.Combat;
using Game.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 내 인벤토리 바 (화면 아래 10칸): 아이콘(없으면 아이템 색)과 개수. 개수가 늘어난 칸은 잠깐 반짝인다
    /// (날아오는 연출이 끝날 즈음에 맞춰 조금 늦게). 칸은 템플릿 하나를 Awake에서 복제해 만든다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class InventoryBarView : MonoBehaviour
    {
        [Tooltip("칸 템플릿 (자식: Icon(Image), Count(TMP)). 꺼 둔다")]
        [SerializeField] private RectTransform _slotTemplate;
        [SerializeField] private RectTransform _row;
        [SerializeField, Min(1)] private int _slotCount = 10;
        [SerializeField] private Color _flashColor = new Color(1f, 0.95f, 0.6f, 1f);
        [Tooltip("반짝임 시작을 늦춘다 (초, 날아오는 연출 길이)")]
        [SerializeField] private float _flashDelay = 0.25f;
        [SerializeField] private float _flashDuration = 0.3f;

        private struct SlotView
        {
            public Image Background;
            public Image Icon;
            public TMP_Text Count;
            public Color BaseBackground;
            public int ShownItem;
            public int ShownCount;
            public float FlashAt;
        }

        private SlotView[] _views;
        private PlayerInventory _inventory;
        private bool _dirty;
        private bool _flashing;

        private void Awake()
        {
            _slotTemplate.gameObject.SetActive(false);
            _views = new SlotView[_slotCount];
            for (int i = 0; i < _slotCount; i++)
            {
                RectTransform slot = Instantiate(_slotTemplate, _row);
                slot.name = "Slot" + i;
                slot.gameObject.SetActive(true);
                Image bg = slot.GetComponent<Image>();
                _views[i] = new SlotView
                {
                    Background = bg,
                    Icon = slot.Find("Icon").GetComponent<Image>(),
                    Count = slot.Find("Count").GetComponent<TMP_Text>(),
                    BaseBackground = bg.color,
                    ShownItem = int.MinValue,
                    FlashAt = -1f,
                };
            }
            PlayerAvatar.LocalPlayerSpawned += Bind;
            PlayerAvatar.LocalPlayerDespawned += Unbind;
        }

        private void OnDestroy()
        {
            PlayerAvatar.LocalPlayerSpawned -= Bind;
            PlayerAvatar.LocalPlayerDespawned -= Unbind;
            if (_inventory != null) _inventory.Changed -= MarkDirty;
        }

        private void Bind(PlayerAvatar avatar)
        {
            if (_inventory != null) _inventory.Changed -= MarkDirty;
            _inventory = avatar.Inventory;
            if (_inventory == null) return;
            _inventory.Changed += MarkDirty;
            for (int i = 0; i < _views.Length; i++) { _views[i].ShownItem = int.MinValue; _views[i].ShownCount = 0; }
            _dirty = true;
        }

        private void Unbind(PlayerAvatar avatar)
        {
            if (_inventory != null) _inventory.Changed -= MarkDirty;
            _inventory = null;
        }

        private bool TryBindExisting()
        {
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (!avatar.IsOwner) continue;
                Bind(avatar);
                return _inventory != null;
            }
            return false;
        }

        private void MarkDirty() => _dirty = true;

        private void Update()
        {
            if (_inventory == null && !TryBindExisting()) return;
            if (_dirty) Refresh();
            if (_flashing) Flash();
        }

        // 바뀐 칸만 다시 그린다 (글자는 개수가 바뀔 때만 → 매 프레임 할당 없음)
        private void Refresh()
        {
            _dirty = false;
            ItemCatalog catalog = _inventory.Catalog;
            int count = Mathf.Min(_views.Length, _inventory.SlotCount);
            for (int i = 0; i < count; i++)
            {
                InventorySlot slot = _inventory.GetSlot(i);
                ref SlotView v = ref _views[i];
                if (slot.ItemId == v.ShownItem && slot.Count == v.ShownCount) continue;

                bool gained = slot.ItemId == v.ShownItem ? slot.Count > v.ShownCount : slot.Count > 0;
                bool firstDraw = v.ShownItem == int.MinValue;
                v.ShownItem = slot.ItemId;
                v.ShownCount = slot.Count;

                ItemData item = slot.Count > 0 ? catalog.Get(slot.ItemId) : null;
                if (item == null)
                {
                    v.Icon.enabled = false;
                    v.Count.text = string.Empty;
                    v.Background.color = v.BaseBackground;
                    continue;
                }
                v.Icon.enabled = true;
                v.Icon.sprite = item.Icon;
                v.Icon.color = item.Icon != null ? Color.white : item.Color;
                v.Count.text = slot.Count.ToString();
                if (gained && !firstDraw)
                {
                    v.FlashAt = Time.time + _flashDelay;
                    _flashing = true;
                }
            }
        }

        private void Flash()
        {
            bool any = false;
            for (int i = 0; i < _views.Length; i++)
            {
                ref SlotView v = ref _views[i];
                if (v.FlashAt < 0f) continue;
                float t = (Time.time - v.FlashAt) / _flashDuration;
                if (t < 0f) { any = true; continue; }
                if (t >= 1f)
                {
                    v.Background.color = v.BaseBackground;
                    v.FlashAt = -1f;
                    continue;
                }
                v.Background.color = Color.Lerp(_flashColor, v.BaseBackground, t);
                any = true;
            }
            _flashing = any;
        }
    }
}
