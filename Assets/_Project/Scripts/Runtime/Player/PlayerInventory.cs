using System;
using Game.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>인벤토리 한 칸 (네트워크 동기화용).</summary>
    public struct InventorySlot : INetworkSerializeByMemcpy, IEquatable<InventorySlot>
    {
        public int ItemId;
        public int Count;

        public bool Equals(InventorySlot other) => ItemId == other.ItemId && Count == other.Count;
        public override bool Equals(object obj) => obj is InventorySlot other && Equals(other);
        public override int GetHashCode() => ItemId * 397 ^ Count;
    }

    /// <summary>
    /// 플레이어별 인벤토리. 규칙은 <see cref="Inventory"/>(순수 C#)를 서버가 쓰고, 칸 내용만 NetworkList로 동기화한다.
    /// 죽으면 비운다 (<see cref="PlayerHealth"/>). 엔진·상점에서 꺼내기는 7번·마일스톤 2.
    /// 실행: 넣기·비우기 서버, 읽기(HUD) 모두.
    /// </summary>
    public sealed class PlayerInventory : NetworkBehaviour
    {
        [SerializeField] private LootSettings _settings;
        [SerializeField] private ItemCatalog _catalog;

        private readonly NetworkList<InventorySlot> _slots = new NetworkList<InventorySlot>();
        private Inventory _server;

        /// <summary>칸 내용이 바뀜. 실행: 모두, 로컬.</summary>
        public event Action Changed;

        public int SlotCount => _slots.Count;
        public InventorySlot GetSlot(int index) => _slots[index];
        public ItemCatalog Catalog => _catalog;

        public override void OnNetworkSpawn()
        {
            _slots.OnListChanged += HandleListChanged;
            if (!IsServer) return;
            _server = new Inventory(_settings.SlotCount);
            _slots.Clear();
            for (int i = 0; i < _server.SlotCount; i++) _slots.Add(new InventorySlot { ItemId = Inventory.EmptyItem });
        }

        public override void OnNetworkDespawn() => _slots.OnListChanged -= HandleListChanged;

        /// <summary>넣는다. 반환: 실제로 들어간 개수 (가득 차면 일부만). 실행: 서버.</summary>
        public int ServerAdd(int itemId, int count)
        {
            if (!IsServer || _server == null) return 0;
            ItemData item = _catalog.Get(itemId);
            if (item == null) return 0;
            int added = _server.TryAdd(itemId, count, item.MaxStack);
            if (added > 0) Sync();
            return added;
        }

        /// <summary>이 아이템 총 개수. 실행: 서버.</summary>
        public int ServerCount(int itemId) => _server != null ? _server.Count(itemId) : 0;

        /// <summary>꺼낸다 (엔진·상점). 모자라면 아무것도 안 꺼내고 false. 실행: 서버.</summary>
        public bool ServerRemove(int itemId, int count)
        {
            if (!IsServer || _server == null || !_server.TryRemove(itemId, count)) return false;
            Sync();
            return true;
        }

        /// <summary>이 아이템 총 개수 (동기화된 칸으로 계산, HUD용). 실행: 모두.</summary>
        public int CountSynced(int itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Count; i++)
                if (_slots[i].ItemId == itemId) total += _slots[i].Count;
            return total;
        }

        /// <summary>전부 비움 (사망). 실행: 서버.</summary>
        public void ServerClear()
        {
            if (!IsServer || _server == null) return;
            _server.Clear();
            Sync();
        }

        // 서버: 바뀐 칸만 동기화 목록에 쓴다
        private void Sync()
        {
            for (int i = 0; i < _server.SlotCount; i++)
            {
                InventorySlotData s = _server.GetSlot(i);
                var slot = new InventorySlot { ItemId = s.ItemId, Count = s.Count };
                if (!_slots[i].Equals(slot)) _slots[i] = slot;
            }
        }

        private void HandleListChanged(NetworkListEvent<InventorySlot> change) => Changed?.Invoke();
    }
}
