namespace Game.Player
{
    /// <summary>
    /// 판정을 미뤄 둔 피해 목록 (플레이어당 하나). 들어온 순서대로 기한이 오면 꺼낸다. 고정 크기, 할당 없음.
    /// 한 플레이어가 0.4초 안에 받는 공격은 몇 번뿐이라 작게 둔다. 가득 차면 넣지 못한다(호출하는 쪽이 바로 판정).
    /// 실행: 서버 (<see cref="PlayerHealth"/>가 감싼다). 순수 C#.
    /// </summary>
    public sealed class DeferredDamage
    {
        private readonly double[] _strikeTimes;
        private readonly double[] _dueTimes;
        private readonly int[] _amounts;
        private int _head;

        public DeferredDamage(int capacity = 8)
        {
            _strikeTimes = new double[capacity];
            _dueTimes = new double[capacity];
            _amounts = new int[capacity];
        }

        /// <summary>미뤄 둔 개수.</summary>
        public int Count { get; private set; }

        /// <summary>미뤄 둔다. 기한은 늘 늦게 넣은 것이 같거나 뒤라는 가정(지연은 플레이어마다 거의 일정)이지만, 아니어도 순서대로만 꺼낸다.</summary>
        /// <returns>가득 차서 못 넣었으면 false.</returns>
        public bool TryAdd(double strikeTime, double dueTime, int amount)
        {
            if (Count == _amounts.Length) return false;
            int i = (_head + Count) % _amounts.Length;
            _strikeTimes[i] = strikeTime;
            _dueTimes[i] = dueTime;
            _amounts[i] = amount;
            Count++;
            return true;
        }

        /// <summary>가장 먼저 넣은 피해의 기한이 지났으면 꺼낸다.</summary>
        public bool TryTakeDue(double now, out double strikeTime, out int amount)
        {
            strikeTime = 0;
            amount = 0;
            if (Count == 0 || now < _dueTimes[_head]) return false;
            strikeTime = _strikeTimes[_head];
            amount = _amounts[_head];
            _head = (_head + 1) % _amounts.Length;
            Count--;
            return true;
        }

        /// <summary>모두 버린다 (사망·순간이동).</summary>
        public void Clear()
        {
            _head = 0;
            Count = 0;
        }
    }
}
