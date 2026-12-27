namespace Game.Ship
{
    /// <summary>구매 판정 결과. 네트워크로 1바이트로 보낸다.</summary>
    public enum ShopResult : byte
    {
        Ok,
        /// <summary>없는 상품이거나 지금은 팔지 않음</summary>
        NotForSale,
        /// <summary>영구 해금인데 이미 가짐</summary>
        AlreadyOwned,
        /// <summary>한 번 살 때 받는 개수가 다 들어갈 자리가 없음</summary>
        Full,
        NotEnoughGold,
        /// <summary>우주선 밖·사망·상점에서 멂</summary>
        OutOfReach,
    }

    /// <summary>
    /// 상점 구매 규칙. 상태를 바꾸지 않고 판정만 한다 → 서버의 실제 판정과 화면의 버튼 표시가 같은 함수를 쓴다.
    /// 이유가 여럿이면 골드를 더 모아도 소용없는 것(가짐·가득)을 먼저 알려 준다.
    /// 실행: 서버(판정), 소유자(표시). 순수 C#.
    /// </summary>
    public static class ShopRules
    {
        /// <summary>소모품: 가진 개수 + 받는 개수가 상한을 넘으면 팔지 않는다 (limit 0 = 상한 없음). 일부만 주고 값을 다 받지 않게.</summary>
        public static ShopResult CheckItem(int gold, int price, int have, int amount, int limit)
        {
            if (limit > 0 && have + amount > limit) return ShopResult.Full;
            return CheckGold(gold, price);
        }

        /// <summary>영구 해금: 한 번만 산다.</summary>
        public static ShopResult CheckUnlock(int gold, int price, bool owned) =>
            owned ? ShopResult.AlreadyOwned : CheckGold(gold, price);

        private static ShopResult CheckGold(int gold, int price) =>
            gold >= price ? ShopResult.Ok : ShopResult.NotEnoughGold;
    }
}
