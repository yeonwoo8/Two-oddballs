using System;

namespace Game.Player
{
    /// <summary>
    /// 플레이어가 들고 있는 것: 아이템 종류마다 개수 하나와 들 수 있는 상한 (0 = 상한 없음).
    /// 상한은 종류별이다 → 남은 이전 행성 보석이 새 행성 보석의 자리를 빼앗지 않는다.
    /// 많이 들수록 죽을 때 많이 잃는 것이 위험 요소다.
    /// 실행: 서버 (<see cref="PlayerInventory"/>가 감싸 동기화). 순수 C#, 할당 없음.
    /// </summary>
    public sealed class Inventory
    {
        private readonly int[] _counts;
        private readonly int[] _limits;

        /// <param name="limits">아이템 번호별 상한 (0 = 없음). 길이 = 아이템 종류 수.</param>
        public Inventory(int[] limits)
        {
            _limits = limits;
            _counts = new int[limits.Length];
        }

        /// <summary>아이템 종류 수.</summary>
        public int Kinds => _counts.Length;

        /// <summary>상한까지만 넣는다. 반환: 실제로 들어간 개수 (없는 아이템이거나 가득 찼으면 0).</summary>
        public int Add(int itemId, int count)
        {
            if (!IsKnown(itemId) || count <= 0) return 0;
            int limit = _limits[itemId];
            int added = limit > 0 ? Math.Min(count, Math.Max(0, limit - _counts[itemId])) : count;
            _counts[itemId] += added;
            return added;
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
