using Game.Ship;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>정책 표에 숫자로 적기 어려운 상점 규칙. 숫자 사례는 <see cref="ShopPolicyTests"/>가 표에서 읽는다.</summary>
    public sealed class ShopRulesTests
    {
        private const int Full = 2;
        private const double Refill = 300d;

        [Test]
        public void RefillTime_StartsWhenLastOneSells_NotTheFirst()
        {
            StockState s = StockRules.Take(default, Full, Refill, now: 0d);
            s = StockRules.Take(s, Full, Refill, now: 100d);
            Assert.AreEqual(300, StockRules.SecondsLeft(s, Full, 100d));
            Assert.AreEqual(0, StockRules.Left(s, Full, 399d));
            Assert.AreEqual(Full, StockRules.Left(s, Full, 400d));
        }

        [Test]
        public void AfterRefill_CountsFromFullAgain()
        {
            StockState s = StockRules.Take(StockRules.Take(default, Full, Refill, 0d), Full, Refill, 0d);
            s = StockRules.Take(s, Full, Refill, 500d);
            Assert.AreEqual(Full - 1, StockRules.Left(s, Full, 500d));
            Assert.AreEqual(Full - 1, StockRules.Left(s, Full, 5000d), "남아 있으면 시간이 지나도 채우지 않는다");
        }

        [Test]
        public void TakeWhenSoldOut_DoesNotRestartTimer()
        {
            StockState s = StockRules.Take(default, 1, Refill, 0d);
            s = StockRules.Take(s, 1, Refill, 200d);
            Assert.AreEqual(100, StockRules.SecondsLeft(s, 1, 200d));
        }

        [Test, Policy("SHOP-17")]
        public void EachStock_IsSeparate()
        {
            StockState a = StockRules.Take(default, 1, Refill, 0d);
            StockState b = default;
            Assert.AreEqual(0, StockRules.Left(a, 1, 1d));
            Assert.AreEqual(1, StockRules.Left(b, 1, 1d));
        }
    }
}
