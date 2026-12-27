using System;
using Game.Combat;
using Game.Player;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>상점 상품 하나. Unlock이 None이면 아이템, 아니면 영구 해금.</summary>
    [Serializable]
    public sealed class ShopProduct
    {
        [Tooltip("끄면 팔지 않는다 (서버도 거절)")]
        [SerializeField] private bool _onSale = true;
        [SerializeField, Min(1)] private int _price = 1;

        [Header("아이템")]
        [SerializeField] private ItemData _item;
        [Tooltip("한 번 살 때 받는 개수")]
        [SerializeField, Min(1)] private int _amount = 1;
        [Tooltip("한 사람이 리필 전까지 살 수 있는 횟수 (0 = 제한 없음)")]
        [SerializeField, Min(0)] private int _stock;
        [Tooltip("다 산 뒤 다시 차기까지 (초)")]
        [SerializeField, Min(0f)] private float _refillSeconds = 300f;

        [Header("영구 해금 (None이면 아이템)")]
        [SerializeField] private PlayerUnlock _unlock;
        [SerializeField] private string _unlockName;
        [SerializeField] private Sprite _unlockIcon;

        public bool OnSale => _onSale;
        public int Price => _price;
        public ItemData Item => _item;
        public int Amount => _amount;
        public int Stock => _stock;
        public float RefillSeconds => _refillSeconds;
        public bool HasStock => !IsUnlock && _stock > 0;
        public PlayerUnlock Unlock => _unlock;
        public bool IsUnlock => _unlock != PlayerUnlock.None;
        public string DisplayName => IsUnlock ? _unlockName : _item != null ? _item.DisplayName : string.Empty;
        public Sprite Icon => IsUnlock ? _unlockIcon : _item != null ? _item.Icon : null;
    }

    /// <summary>상점 판매 목록과 수치. 네트워크로는 목록의 번호만 보낸다 (모두 같은 에셋을 가지므로 가격은 보내지 않는다).</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Ship/Shop Data", fileName = "ShopData")]
    public sealed class ShopData : ScriptableObject
    {
        [Tooltip("값을 치르는 아이템 (골드)")]
        [SerializeField] private ItemData _currency;
        [SerializeField] private ShopProduct[] _products;
        [Tooltip("상점 앞에서 E가 먹는 거리 (m, XZ). 엔진 거리와 겹치지 않게 둔다")]
        [SerializeField, Min(0.1f)] private float _range = 2.5f;
        [Tooltip("서버 검증 여유 (m)")]
        [SerializeField, Min(0f)] private float _serverTolerance = 0.5f;

        public ItemData Currency => _currency;
        public int Count => _products != null ? _products.Length : 0;
        public float Range => _range;
        public float ServerRange => _range + _serverTolerance;

        /// <summary>번호에 맞는 상품. 범위 밖이면 null.</summary>
        public ShopProduct Get(int index) => index >= 0 && index < Count ? _products[index] : null;
    }
}
