namespace Game.Player
{
    /// <summary>인벤토리 한 칸. 빈 칸은 <see cref="Inventory.EmptyItem"/>.</summary>
    public struct InventorySlotData
    {
        public int ItemId;
        public int Count;
    }

    /// <summary>
    /// 플레이어 인벤토리 규칙 (기획서 6장: 10칸, 칸당 최대 30개). 같은 아이템 칸을 먼저 채우고, 넘치면 빈 칸에.
    /// 다 차면 들어간 만큼만 돌려준다 (나머지는 바닥에 남는다).
    /// 실행: 서버 (<see cref="PlayerInventory"/>가 감싸 동기화). 순수 C#, 할당 없음.
    /// </summary>
    public sealed class Inventory
    {
        public const int EmptyItem = -1;

        private readonly InventorySlotData[] _slots;

        public Inventory(int slotCount)
        {
            _slots = new InventorySlotData[slotCount];
            Clear();
        }

        public int SlotCount => _slots.Length;

        /// <summary>칸 내용 (읽기 전용 복사).</summary>
        public InventorySlotData GetSlot(int index) => _slots[index];

        /// <summary>넣는다. 반환: 실제로 들어간 개수 (0 ~ count).</summary>
        public int TryAdd(int itemId, int count, int maxStack)
        {
            if (itemId == EmptyItem || count <= 0 || maxStack <= 0) return 0;
            int left = count;

            // 1) 같은 아이템 칸 채우기
            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                if (_slots[i].ItemId != itemId) continue;
                int space = maxStack - _slots[i].Count;
                if (space <= 0) continue;
                int put = space < left ? space : left;
                _slots[i].Count += put;
                left -= put;
            }

            // 2) 빈 칸에
            for (int i = 0; i < _slots.Length && left > 0; i++)
            {
                if (_slots[i].ItemId != EmptyItem) continue;
                int put = maxStack < left ? maxStack : left;
                _slots[i].ItemId = itemId;
                _slots[i].Count = put;
                left -= put;
            }

            return count - left;
        }

        /// <summary>이 아이템 총 개수.</summary>
        public int Count(int itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].ItemId == itemId) total += _slots[i].Count;
            return total;
        }

        /// <summary>꺼낸다 (엔진·상점). 모자라면 아무것도 안 꺼내고 false. 뒤 칸부터 뺀다.</summary>
        public bool TryRemove(int itemId, int count)
        {
            if (count <= 0) return true;
            if (Count(itemId) < count) return false;
            int left = count;
            for (int i = _slots.Length - 1; i >= 0 && left > 0; i--)
            {
                if (_slots[i].ItemId != itemId) continue;
                int take = _slots[i].Count < left ? _slots[i].Count : left;
                _slots[i].Count -= take;
                left -= take;
                if (_slots[i].Count == 0) _slots[i].ItemId = EmptyItem;
            }
            return true;
        }

        /// <summary>전부 비움 (사망).</summary>
        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = new InventorySlotData { ItemId = EmptyItem, Count = 0 };
        }
    }
}
