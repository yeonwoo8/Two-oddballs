using System;

namespace Game.Player
{
    /// <summary>
    /// 플레이어가 들고 있는 것: 아이템 종류마다 개수 하나 (기획서 6장 "부착형 인벤토리", 칸도 상한도 없음).
    /// 많이 들수록 죽을 때 많이 잃는 것이 위험 요소다.
    /// 실행: 서버 (<see cref="PlayerInventory"/>가 감싸 동기화). 순수 C#, 할당 없음.
    /// </summary>
    public sealed class Inventory
    {
        private readonly int[] _counts;

        /// <param name="itemKinds">아이템 종류 수 (아이템 번호 0 ~ itemKinds-1).</param>
        public Inventory(int itemKinds) => _counts = new int[itemKinds];

        /// <summary>아이템 종류 수.</summary>
        public int Kinds => _counts.Length;

        /// <summary>넣는다. 반환: 실제로 들어간 개수 (없는 아이템이면 0).</summary>
        public int Add(int itemId, int count)
        {
            if (!IsKnown(itemId) || count <= 0) return 0;
            _counts[itemId] += count;
            return count;
        }

        /// <summary>이 아이템 개수.</summary>
        public int Count(int itemId) => IsKnown(itemId) ? _counts[itemId] : 0;

        /// <summary>꺼낸다 (엔진·상점). 모자라면 아무것도 안 꺼내고 false.</summary>
        public bool TryRemove(int itemId, int count)
        {
            if (count <= 0) return true;
            if (Count(itemId) < count) return false;
            _counts[itemId] -= count;
            return true;
        }

        /// <summary>전부 비움 (사망).</summary>
        public void Clear() => Array.Clear(_counts, 0, _counts.Length);

        private bool IsKnown(int itemId) => itemId >= 0 && itemId < _counts.Length;
    }
}
