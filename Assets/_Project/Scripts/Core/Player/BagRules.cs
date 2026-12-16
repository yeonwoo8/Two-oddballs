using Unity.Mathematics;

namespace Game.Player
{
    /// <summary>가방이 찬 정도 (표시등 색).</summary>
    public enum BagLevel : byte
    {
        Low,
        Half,
        High,
        Full,
    }

    /// <summary>
    /// 가방 표시등·들썩임 규칙. 값은 동기화된 개수로 각자 계산하므로 동료 가방의 상태도 같은 색으로 보인다.
    /// 실행: 모두, 로컬 (표시용). 순수 C#.
    /// </summary>
    public static class BagRules
    {
        /// <summary>찬 정도. 경계는 퍼센트 (예: 50, 80). 정말 다 찼을 때만 Full, 상한이 없으면(0) 언제나 Low.</summary>
        public static BagLevel Level(int count, int limit, int halfPercent, int highPercent)
        {
            if (limit <= 0) return BagLevel.Low;
            if (count >= limit) return BagLevel.Full;
            long scaled = (long)count * 100;
            if (scaled >= (long)highPercent * limit) return BagLevel.High;
            return scaled >= (long)halfPercent * limit ? BagLevel.Half : BagLevel.Low;
        }

        /// <summary>천천히 깜빡이는 밝기 (1 → min → 1).</summary>
        public static float Blink(float time, float period, float min) =>
            math.lerp(min, 1f, 0.5f + 0.5f * math.cos(time / period * 2f * math.PI));

        /// <summary>뚜껑이 들썩이는 높이 (0~1): 크게 한 번, 작게 한 번 튀고 닫힌다. 밖의 시간은 0.</summary>
        public static float LidPop(float elapsed, float duration)
        {
            if (elapsed <= 0f || elapsed >= duration) return 0f;
            const float firstHop = 0.65f;
            float t = elapsed / duration;
            return t < firstHop ? Hop(t / firstHop) : 0.35f * Hop((t - firstHop) / (1f - firstHop));
        }

        private static float Hop(float t) => 4f * t * (1f - t);
    }
}
