using System;

namespace Game.Ship
{
    /// <summary>한 사람의 상품 하나 재고. 기본값(0)이 곧 가득 찬 상태라 처음에 채워 넣을 것이 없다.</summary>
    public readonly struct StockState
    {
        /// <summary>지난 리필 뒤로 산 개수</summary>
        public readonly int Sold;
        /// <summary>다시 차는 서버 시각 (품절일 때만 의미 있음)</summary>
        public readonly double RefillAt;

        public StockState(int sold, double refillAt)
        {
            Sold = sold;
            RefillAt = refillAt;
        }
    }

    /// <summary>
    /// 재고와 리필 규칙 (정책 SHOP-13~16). 타이머를 돌리지 않고 "다시 차는 시각"만 두고 볼 때마다 계산한다
    /// → 품절될 때 한 번만 보내면 되고, 시각을 넣어 바로 테스트할 수 있다.
    /// 실행: 서버(판정), 소유자(표시). 순수 C#.
    /// </summary>
    public static class StockRules
    {
        /// <summary>지금 남은 개수. 다 팔렸고 리필 시각이 지났으면 가득.</summary>
        public static int Left(in StockState state, int full, double now)
        {
            if (state.Sold < full) return full - state.Sold;
            return now >= state.RefillAt ? full : 0;
        }

        /// <summary>하나 판다. 이번에 다 팔리면 그때부터 리필 시간을 잰다. 품절이면 그대로.</summary>
        public static StockState Take(in StockState state, int full, double refillSeconds, double now)
        {
            int left = Left(state, full, now);
            if (left <= 0) return state;
            int sold = full - left + 1;
            return new StockState(sold, sold >= full ? now + refillSeconds : 0d);
        }

        /// <summary>리필까지 남은 초 (올림). 품절이 아니면 0.</summary>
        public static int SecondsLeft(in StockState state, int full, double now) =>
            Left(state, full, now) > 0 ? 0 : (int)Math.Ceiling(state.RefillAt - now);
    }
}
