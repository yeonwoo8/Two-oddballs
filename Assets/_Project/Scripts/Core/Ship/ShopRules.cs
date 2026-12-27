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
        /// <summary>내 재고를 다 삼 (리필을 기다림)</summary>
        SoldOut,
        NotEnoughGold,
        /// <summary>우주선 밖·사망·상점에서 멂</summary>
        OutOfReach,
    }

    /// <summary>
    /// 상점 구매 규칙. 상태를 바꾸지 않고 판정만 한다 → 서버의 실제 판정과 화면의 버튼 표시가 같은 함수를 쓴다.
    /// 이유가 여럿이면 골드를 더 모아도 소용없는 것(가짐·품절)을 먼저 알려 준다.
    /// 실행: 서버(판정), 소유자(표시). 순수 C#.
    /// </summary>
    public static class ShopRules
    {
        /// <summary>소모품: 내 재고가 남아 있어야 산다. 이미 몇 개를 들고 있는지는 보지 않는다.</summary>
        public static ShopResult CheckItem(int gold, int price, int stockLeft) =>
            stockLeft <= 0 ? ShopResult.SoldOut : CheckGold(gold, price);

        /// <summary>영구 해금: 한 번만 산다.</summary>
        public static ShopResult CheckUnlock(int gold, int price, bool owned) =>
            owned ? ShopResult.AlreadyOwned : CheckGold(gold, price);

        private static ShopResult CheckGold(int gold, int price) =>
            gold >= price ? ShopResult.Ok : ShopResult.NotEnoughGold;
    }
}
