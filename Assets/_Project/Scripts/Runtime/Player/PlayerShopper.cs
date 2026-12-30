using System;
using Game.Ship;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 상점 열기와 사기. 상점 앞에서 E로 열고, E·Esc를 누르거나 멀어지면 닫힌다 (화면은 <see cref="LocalOpenChanged"/>를 구독).
    /// 살 때 소유자는 상품 번호만 보내고, 서버가 자리·골드·재고를 다시 확인해 값을 빼고 상품을 준다.
    /// 가격은 서버의 <see cref="ShopData"/>에서 읽으므로 클라가 보낸 값을 믿을 일이 없다. 안 되면 아무것도 바뀌지 않는다.
    /// 실행: 입력·요청·표시 소유자, 판정·지급 서버, 결과 알림 소유자.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar), typeof(PlayerUnlocks), typeof(PlayerShopStock))]
    public sealed class PlayerShopper : NetworkBehaviour, IRollBlocker
    {
        [Tooltip("상점 열기·닫기 버튼 (Player/Interact, E)")]
        [SerializeField] private InputActionReference _interactAction;
        [Tooltip("닫기 (UI/Cancel, Esc)")]
        [SerializeField] private InputActionReference _cancelAction;

        private PlayerAvatar _avatar;
        private PlayerUnlocks _unlocks;
        private PlayerShopStock _stock;
        private PlayerLooter _looter;

        /// <summary>내 캐릭터가 상점을 엶 (닫으면 null). 화면이 구독. 실행: 소유자, 로컬.</summary>
        public static event Action<PlayerShopper> LocalOpenChanged;

        /// <summary>내 캐릭터가 지금 상점을 열었나.</summary>
        public static bool LocalOpen { get; private set; }

        public PlayerAvatar Avatar => _avatar;
        public PlayerShopStock Stock => _stock;
        public bool IsOpen { get; private set; }
        public bool BlocksRoll => IsOpen;

        /// <summary>서버의 구매 결과 (상품 번호, 결과). 화면·소리용. 실행: 소유자, 로컬.</summary>
        public event Action<int, ShopResult> Bought;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _unlocks = GetComponent<PlayerUnlocks>();
            _stock = GetComponent<PlayerShopStock>();
            _looter = GetComponent<PlayerLooter>();
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _interactAction.action.Enable();
            _cancelAction.action.Enable();
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) SetOpen(false);
            enabled = false;
        }

        // 소유자
        private void Update()
        {
            ShipShop shop = ShipShop.Current;
            bool canUse = shop != null && shop.IsInReach(_avatar);
            bool pressed = _interactAction.action.WasPressedThisFrame();
            if (!IsOpen)
            {
                if (canUse && pressed && !_looter.TookPressThisFrame) SetOpen(true);
            }
            else if (!canUse || pressed || _cancelAction.action.WasPressedThisFrame()) SetOpen(false);
        }

        private void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            LocalOpen = open;
            LocalOpenChanged?.Invoke(open ? this : null);
        }

        /// <summary>구매 요청. 실행: 소유자.</summary>
        public void RequestBuy(int index)
        {
            if (IsOwner && index >= 0 && index <= byte.MaxValue) BuyRpc((byte)index);
        }

        /// <summary>지금 살 수 있나 (동기화된 값으로, 버튼 표시용). 최종 판정은 서버. 실행: 소유자.</summary>
        public ShopResult Preview(int index)
        {
            ShipShop shop = ShipShop.Current;
            if (shop == null || !shop.IsInReach(_avatar)) return ShopResult.OutOfReach;
            return Check(shop.Data, index);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void BuyRpc(byte index) => BoughtRpc(index, ServerBuy(index));

        /// <summary>산다. Ok가 아니면 골드도 상품도 그대로다. 실행: 서버.</summary>
        public ShopResult ServerBuy(int index)
        {
            ShipShop shop = ShipShop.Current;
            if (!IsServer || shop == null || !shop.ServerIsInReach(_avatar)) return ShopResult.OutOfReach;

            ShopResult result = Check(shop.Data, index);
            if (result != ShopResult.Ok) return result;

            ShopProduct product = shop.Data.Get(index);
            PlayerInventory inventory = _avatar.Inventory;
            if (!inventory.ServerRemove(inventory.Catalog.IdOf(shop.Data.Currency), product.Price)) return ShopResult.NotEnoughGold;
            _stock.ServerTake(index, product);
            if (product.IsUnlock) _unlocks.ServerGrant(product.Unlock);
            else inventory.ServerAdd(inventory.Catalog.IdOf(product.Item), product.Amount);
            return ShopResult.Ok;
        }

        // 서버 판정과 소유자 표시가 같은 길을 지난다. 서버에서 동기화 값은 곧 서버 값이다 (NetworkList를 서버가 바로 쓴다)
        private ShopResult Check(ShopData data, int index)
        {
            ShopProduct product = data.Get(index);
            if (product == null || !product.OnSale) return ShopResult.NotForSale;

            PlayerInventory inventory = _avatar.Inventory;
            int gold = inventory.CountSynced(inventory.Catalog.IdOf(data.Currency));
            if (product.IsUnlock) return ShopRules.CheckUnlock(gold, product.Price, _unlocks.Has(product.Unlock));

            int itemId = inventory.Catalog.IdOf(product.Item);
            if (itemId < 0) return ShopResult.NotForSale; // 카탈로그에 없는 아이템: 값만 받지 않게
            return ShopRules.CheckItem(gold, product.Price, _stock.Left(index, product));
        }

        [Rpc(SendTo.Owner)]
        private void BoughtRpc(byte index, ShopResult result) => Bought?.Invoke(index, result);
    }
}
