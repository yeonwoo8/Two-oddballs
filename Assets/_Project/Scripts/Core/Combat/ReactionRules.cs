namespace Game.Combat
{
    /// <summary>몬스터 하나에 남은 색 표식 상태 (서버).</summary>
    public struct ReactionMark
    {
        /// <summary>표식 색 = 쏜 사람의 스킨 번호. 없으면 <see cref="ReactionRules.NoColor"/>.</summary>
        public int Color;
        public double ExpiresAt;
        /// <summary>이 시각 전에는 반응하지 않는다 (적당 쿨타임).</summary>
        public double CooldownUntil;

        public static ReactionMark None => new ReactionMark { Color = ReactionRules.NoColor };
    }

    /// <summary>명중 한 번의 결과.</summary>
    public enum ReactionOutcome : byte
    {
        Marked,   // 표식을 남김 (없었거나, 같은 색이거나, 쿨타임 중)
        Reacted,  // 다른 색 표식을 소모하고 반응 폭발
    }

    /// <summary>표식 수치 (ReactionSettings에서 만든다).</summary>
    public readonly struct ReactionParams
    {
        public readonly float MarkSeconds;
        public readonly float CooldownSeconds;

        public ReactionParams(float markSeconds, float cooldownSeconds)
        {
            MarkSeconds = markSeconds;
            CooldownSeconds = cooldownSeconds;
        }
    }

    /// <summary>
    /// 두 색 반응: 다른 색 표식이 남아 있는 적을 맞히면 표식을 소모하고 반응한다.
    /// 반응을 일으킨 탄은 새 표식을 남기지 않는다 (번갈아 맞힐 때마다 연달아 터지지 않게). 같은 적은 쿨타임 동안 반응하지 않는다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class ReactionRules
    {
        public const int NoColor = -1;

        public static bool IsActive(in ReactionMark mark, double now) => mark.Color != NoColor && now < mark.ExpiresAt;

        /// <summary>쿨타임만 없앤다 (표식은 그대로). 돌진 준비가 시작될 때: 직전에 반응이 터졌어도 끊을 기회가 늘 있게.</summary>
        public static void ClearCooldown(ref ReactionMark mark) => mark.CooldownUntil = 0;

        /// <summary>색 <paramref name="hitColor"/>의 탄이 맞았을 때. 표식 상태를 바꾸고 결과를 돌려준다.</summary>
        public static ReactionOutcome OnHit(ref ReactionMark mark, int hitColor, double now, in ReactionParams p)
        {
            bool otherColor = IsActive(mark, now) && mark.Color != hitColor;
            if (otherColor && now >= mark.CooldownUntil)
            {
                mark.Color = NoColor;
                mark.ExpiresAt = 0;
                mark.CooldownUntil = now + p.CooldownSeconds;
                return ReactionOutcome.Reacted;
            }

            // 새로 남기거나 덮어쓴다 (같은 색이면 시간만 연장, 쿨타임 중의 다른 색은 색을 바꿔 다음 기회를 만든다)
            mark.Color = hitColor;
            mark.ExpiresAt = now + p.MarkSeconds;
            return ReactionOutcome.Marked;
        }
    }

    /// <summary>
    /// 공명 게이지 (두 사람 공용). 반응 폭발로만 차고, 가득 차면 합체 구체(융합)에 전부 쓴다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public sealed class ResonanceGauge
    {
        public int Max { get; }
        public int Current { get; private set; }
        public bool IsFull => Current >= Max;

        public ResonanceGauge(int max)
        {
            Max = max < 1 ? 1 : max;
        }

        /// <summary>충전 (최대를 넘지 않음). 실제로 오른 양.</summary>
        public int Add(int amount)
        {
            if (amount <= 0) return 0;
            int before = Current;
            Current = Current + amount > Max ? Max : Current + amount;
            return Current - before;
        }

        /// <summary>가득 차 있으면 전부 쓰고 true.</summary>
        public bool TrySpendAll()
        {
            if (!IsFull) return false;
            Current = 0;
            return true;
        }

        /// <summary>동기화된 값으로 맞춘다 (클라 표시용이 아니라 서버 복원용).</summary>
        public void Set(int value) => Current = value < 0 ? 0 : value > Max ? Max : value;
    }
}
