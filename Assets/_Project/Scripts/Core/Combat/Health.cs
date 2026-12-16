namespace Game.Combat
{
    /// <summary>피해 한 번의 결과.</summary>
    public readonly struct DamageResult
    {
        /// <summary>실제로 깎인 양 (남은 체력보다 큰 피해는 남은 만큼만).</summary>
        public readonly int Applied;
        /// <summary>이번 피해로 죽었는가 (죽는 순간 한 번만 true).</summary>
        public readonly bool Died;

        public DamageResult(int applied, bool died)
        {
            Applied = applied;
            Died = died;
        }
    }

    /// <summary>
    /// 체력 규칙. 0 아래로 내려가지 않고, 죽은 뒤 들어온 피해는 무시한다 (같은 프레임에 탄 여러 발이 맞아도 사망 처리는 한 번).
    /// 네트워크 컴포넌트는 이 값을 NetworkVariable로 동기화만 한다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public sealed class Health
    {
        public int Max { get; }
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;

        public Health(int max)
        {
            Max = max < 1 ? 1 : max;
            Current = Max;
        }

        /// <summary>피해를 준다. 0 이하 피해와 죽은 뒤 피해는 아무것도 하지 않는다.</summary>
        public DamageResult ApplyDamage(int amount)
        {
            if (amount <= 0 || IsDead) return new DamageResult(0, false);

            int applied = amount < Current ? amount : Current;
            Current -= applied;
            return new DamageResult(applied, IsDead);
        }

        /// <summary>회복한다. 반환: 실제로 오른 양 (가득 찼거나 죽었으면 0).</summary>
        public int Heal(int amount)
        {
            if (amount <= 0 || IsDead) return 0;
            int missing = Max - Current;
            int healed = amount < missing ? amount : missing;
            Current += healed;
            return healed;
        }

        /// <summary>최대 체력으로 되돌린다 (풀에서 다시 꺼낼 때).</summary>
        public void Reset() => Current = Max;
    }
}
