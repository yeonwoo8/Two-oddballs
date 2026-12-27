using System;
using Game.Ship;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>상점 상품 한 줄: 아이콘, 이름, 가격, 남은 재고, 구매 버튼. 못 사면 버튼에 이유(품절이면 리필까지 남은 시간)가 적힌다. 실행: 각자 로컬.</summary>
    public sealed class ShopRowView : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _price;
        [Tooltip("남은 재고 (재고 있는 상품만)")]
        [FormerlySerializedAs("_held")]
        [SerializeField] private TMP_Text _stock;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _buttonText;
        [SerializeField] private CanvasGroup _buttonGroup;
        [SerializeField, Range(0f, 1f)] private float _disabledAlpha = 0.45f;
        [SerializeField] private Color _priceColor = new Color(1f, 0.82f, 0.42f);
        [SerializeField] private Color _priceShortColor = new Color(1f, 0.45f, 0.45f);

        private int _index;
        private ShopResult _shown;
        private int _shownStock = -1;
        private int _shownSeconds = -1;
        private bool _hasShown;

        /// <summary>구매 버튼을 누름 (상품 번호).</summary>
        public event Action<int> Clicked;

        private void Awake() => _button.onClick.AddListener(HandleClick);

        private void HandleClick()
        {
            // 눌린 버튼이 선택된 채 남으면 Space·Enter가 같은 버튼을 다시 눌러 한 번 더 산다
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Clicked?.Invoke(_index);
        }

        /// <summary>이 줄이 보여 줄 상품을 정한다 (한 번).</summary>
        public void Bind(int index, ShopProduct product)
        {
            _index = index;
            _icon.sprite = product.Icon;
            _icon.enabled = product.Icon != null;
            _name.text = product.DisplayName;
            _price.SetText("{0}", product.Price);
            _stock.enabled = product.HasStock;
        }

        /// <summary>바뀐 것만 다시 그린다. refillSeconds는 품절일 때만 쓴다.</summary>
        public void Refresh(ShopResult state, int stockLeft, int refillSeconds)
        {
            if (_stock.enabled && stockLeft != _shownStock)
            {
                _shownStock = stockLeft;
                _stock.SetText("{0} left", stockLeft);
            }
            if (state == ShopResult.SoldOut) ShowRefill(refillSeconds);
            if (_hasShown && state == _shown) return;
            _hasShown = true;
            _shown = state;
            bool ok = state == ShopResult.Ok;
            _button.interactable = ok;
            _buttonGroup.alpha = ok ? 1f : _disabledAlpha;
            if (state != ShopResult.SoldOut)
            {
                _shownSeconds = -1;
                _buttonText.text = Label(state);
            }
            _price.color = state == ShopResult.NotEnoughGold ? _priceShortColor : _priceColor;
        }

        // 초가 바뀔 때만 글자를 만든다
        private void ShowRefill(int seconds)
        {
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _buttonText.SetText("SOLD OUT\n{0}:{1:00}", seconds / 60, seconds % 60);
        }

        /// <summary>버튼과 안내 글에 쓰는 말.</summary>
        public static string Label(ShopResult state) => state switch
        {
            ShopResult.Ok => "BUY",
            ShopResult.NotForSale => "SOON",
            ShopResult.AlreadyOwned => "OWNED",
            ShopResult.SoldOut => "SOLD OUT",
            ShopResult.NotEnoughGold => "NEED GOLD",
            _ => "TOO FAR",
        };
    }
}
