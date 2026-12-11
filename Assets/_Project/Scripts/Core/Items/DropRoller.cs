using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>드롭 테이블 한 줄: 아이템 번호, 확률(0~1), 개수 범위.</summary>
    public readonly struct DropEntry
    {
        public readonly int ItemId;
        public readonly float Chance;
        public readonly int Min;
        public readonly int Max;

        public DropEntry(int itemId, float chance, int min, int max)
        {
            ItemId = itemId;
            Chance = chance;
            Min = min;
            Max = max < min ? min : max;
        }
    }

    /// <summary>추첨 결과 한 줄: 아이템과 개수 (바닥 뭉치 하나가 된다).</summary>
    public struct DropResult
    {
        public int ItemId;
        public int Count;
    }

    /// <summary>
    /// 드롭 추첨. 항목마다 따로 굴린다 → 골드와 보석이 같이 나올 수 있고, 확률이 그대로 기대값이라 밸런스 계산이 쉽다.
    /// 랜덤은 밖에서 넣는다 (같은 시드 = 같은 결과 → 테스트 가능). 랜덤은 서버에서만 (CLAUDE.md).
    /// 실행: 서버. 순수 C#, 할당 없음.
    /// </summary>
    public static class DropRoller
    {
        /// <summary>결과를 <paramref name="results"/>에 채우고 개수를 돌려준다 (칸이 모자라면 거기까지).</summary>
        public static int Roll(DropEntry[] entries, ref Random rng, DropResult[] results)
        {
            int n = 0;
            for (int i = 0; i < entries.Length && n < results.Length; i++)
            {
                DropEntry e = entries[i];
                // 확률 굴림은 항상 한 번 → 0%·100% 항목이 있어도 뒤 항목의 결과가 바뀌지 않는다
                bool hit = rng.NextFloat() < e.Chance;
                int count = rng.NextInt(e.Min, e.Max + 1);
                if (!hit || count <= 0) continue;
                results[n++] = new DropResult { ItemId = e.ItemId, Count = count };
            }
            return n;
        }
    }

    /// <summary>
    /// 바닥 뭉치 모양 단계: 개수가 많을수록 큰 단계. 서버는 개수만 보내고 각자 같은 규칙으로 모양을 고른다.
    /// 실행: 모두 (표시). 순수 C#.
    /// </summary>
    public static class PileTierRules
    {
        /// <summary>개수에 맞는 단계 번호. <paramref name="minCounts"/>는 오름차순. 비어 있으면 0.</summary>
        public static int Pick(int count, int[] minCounts)
        {
            int tier = 0;
            for (int i = 0; i < minCounts.Length; i++)
                if (count >= minCounts[i]) tier = i;
            return tier;
        }
    }
}
