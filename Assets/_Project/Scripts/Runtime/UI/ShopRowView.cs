using System;
using Game.Ship;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>상점 상품 한 줄: 아이콘, 이름, 가격, 가진 개수, 구매 버튼. 못 사면 버튼에 이유가 적힌다. 실행: 각자 로컬.</summary>
    public sealed class ShopRowView : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _price;
        [Tooltip("가진 개수 / 상한 (상한 있는 아이템만)")]
        [SerializeField] private TMP_Text _held;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _buttonText;
        [SerializeField] private CanvasGroup _buttonGroup;
        [SerializeField, Range(0f, 1f)] private float _disabledAlpha = 0.45f;
        [SerializeField] private Color _priceColor = new Color(1f, 0.82f, 0.42f);
        [SerializeField] private Color _priceShortColor = new Color(1f, 0.45f, 0.45f);

        private int _index;
        private ShopResult _shown;
        private int _shownHeld = -1;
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
            _held.enabled = false;
        }

        /// <summary>바뀐 것만 다시 그린다. limit 0이면 가진 개수를 숨긴다.</summary>
        public void Refresh(ShopResult state, int held, int limit)
        {
            if (limit > 0 && held != _shownHeld)
            {
                _shownHeld = held;
                _held.enabled = true;
                _held.SetText("{0} / {1}", held, limit);
            }
            if (_hasShown && state == _shown) return;
            _hasShown = true;
            _shown = state;
            bool ok = state == ShopResult.Ok;
            _button.interactable = ok;
            _buttonGroup.alpha = ok ? 1f : _disabledAlpha;
            _buttonText.text = Label(state);
            _price.color = state == ShopResult.NotEnoughGold ? _priceShortColor : _priceColor;
        }

        /// <summary>버튼과 안내 글에 쓰는 말.</summary>
        public static string Label(ShopResult state) => state switch
        {
            ShopResult.Ok => "BUY",
            ShopResult.NotForSale => "SOON",
            ShopResult.AlreadyOwned => "OWNED",
            ShopResult.Full => "BAG FULL",
            ShopResult.NotEnoughGold => "NEED GOLD",
            _ => "TOO FAR",
        };
    }
}
