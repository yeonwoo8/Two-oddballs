using System.Collections.Generic;
using Game.Player;
using Game.Ship;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 상점 화면. 내 캐릭터가 상점을 열면(<see cref="PlayerShopper.LocalOpenChanged"/>) 나타난다.
    /// 줄은 <see cref="ShopData"/>의 상품 수만큼 만든다 → 상품을 추가해도 프리팹을 고치지 않는다.
    /// 살 수 있는지는 서버와 같은 규칙(<see cref="PlayerShopper.Preview"/>)으로 보여 주고, 골드·개수는 서버 값이 동기화되면 바뀐다.
    /// 우주선 씬에 있다. 열린 동안만 Update를 돈다. 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _rowParent;
        [Tooltip("한 줄의 본. 상품 수만큼 복사한다")]
        [SerializeField] private ShopRowView _rowTemplate;
        [SerializeField] private float _rowSpacing = 10f;
        [SerializeField] private TMP_Text _goldText;
        [Tooltip("산 결과 (잠깐 보임)")]
        [SerializeField] private TMP_Text _message;
        [SerializeField, Min(0f)] private float _messageSeconds = 1.6f;

        private readonly List<ShopRowView> _rows = new List<ShopRowView>();
        private PlayerShopper _shopper;
        private ShopData _data;
        private int _goldId = -1;
        private int _shownGold = -1;
        private float _messageLeft;

        private void Awake()
        {
            _rowTemplate.gameObject.SetActive(false);
            PlayerShopper.LocalOpenChanged += HandleOpenChanged;
            Hide();
        }

        private void OnDestroy()
        {
            PlayerShopper.LocalOpenChanged -= HandleOpenChanged;
            Hide();
        }

        private void HandleOpenChanged(PlayerShopper shopper)
        {
            Hide();
            if (shopper == null || ShipShop.Current == null) return;
            _shopper = shopper;
            _shopper.Bought += HandleBought;
            Build(ShipShop.Current.Data);
            _goldId = shopper.Avatar.Inventory.Catalog.IdOf(_data.Currency);
            _message.text = string.Empty;
            _canvas.enabled = true;
            enabled = true;
            Refresh();
        }

        private void Hide()
        {
            if (_shopper != null) _shopper.Bought -= HandleBought;
            _shopper = null;
            if (_canvas != null) _canvas.enabled = false;
            enabled = false;
        }

        // 처음 열 때 한 번: 상품 수만큼 줄을 만들고 패널 높이를 맞춘다
        private void Build(ShopData data)
        {
            if (_data == data) return;
            _data = data;
            float height = ((RectTransform)_rowTemplate.transform).rect.height;
            for (int i = 0; i < data.Count; i++)
            {
                ShopRowView row = Instantiate(_rowTemplate, _rowParent);
                row.gameObject.SetActive(true);
                ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -i * (height + _rowSpacing));
                row.Bind(i, data.Get(i));
                row.Clicked += HandleClicked;
                _rows.Add(row);
            }
            float rows = data.Count * (height + _rowSpacing) - _rowSpacing;
            _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, _panel.sizeDelta.y - _rowParent.rect.height + rows);
        }

        private void Update()
        {
            Refresh();
            if (_messageLeft <= 0f) return;
            _messageLeft -= Time.deltaTime;
            if (_messageLeft <= 0f) _message.text = string.Empty;
        }

        private void Refresh()
        {
            PlayerInventory inventory = _shopper.Avatar.Inventory;
            int gold = inventory.CountSynced(_goldId);
            if (gold != _shownGold)
            {
                _shownGold = gold;
                _goldText.SetText("{0}", gold);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                ShopProduct product = _data.Get(i);
                int id = product.IsUnlock ? -1 : inventory.Catalog.IdOf(product.Item);
                _rows[i].Refresh(_shopper.Preview(i), inventory.CountSynced(id), inventory.LimitOf(id));
            }
        }

        private void HandleClicked(int index)
        {
            if (_shopper != null) _shopper.RequestBuy(index);
        }

        private void HandleBought(int index, ShopResult result)
        {
            ShopProduct product = _data.Get(index);
            _message.text = result == ShopResult.Ok && product != null ? product.DisplayName + " bought" : ShopRowView.Label(result);
            _messageLeft = _messageSeconds;
        }
    }
}
