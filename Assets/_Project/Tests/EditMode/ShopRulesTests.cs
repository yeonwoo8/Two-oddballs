using Game.Ship;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    /// <summary>상점 구매 규칙: 골드 경계, 상한, 한 번만 사는 상품, 이유의 우선순위.</summary>
    public sealed class ShopRulesTests
    {
        [TestCase(15, ShopResult.Ok)]
        [TestCase(16, ShopResult.Ok)]
        [TestCase(14, ShopResult.NotEnoughGold)]
        [TestCase(0, ShopResult.NotEnoughGold)]
        public void Item_NeedsFullPrice(int gold, ShopResult expected) =>
            Assert.AreEqual(expected, ShopRules.CheckItem(gold, 15, have: 0, amount: 1, limit: 2));

        [TestCase(1, 1, ShopResult.Ok)]
        [TestCase(2, 1, ShopResult.Full)]
        [TestCase(1, 2, ShopResult.Full)] // 하나만 들어갈 자리에 두 개 묶음은 팔지 않는다
        public void Item_MustFitCompletely(int have, int amount, ShopResult expected) =>
            Assert.AreEqual(expected, ShopRules.CheckItem(100, 15, have, amount, limit: 2));

        [Test]
        public void Item_WithoutLimit_NeverFull() =>
            Assert.AreEqual(ShopResult.Ok, ShopRules.CheckItem(15, 15, have: 9999, amount: 1, limit: 0));

        [Test]
        public void Unlock_IsBoughtOnce()
        {
            Assert.AreEqual(ShopResult.Ok, ShopRules.CheckUnlock(120, 120, owned: false));
            Assert.AreEqual(ShopResult.NotEnoughGold, ShopRules.CheckUnlock(119, 120, owned: false));
            Assert.AreEqual(ShopResult.AlreadyOwned, ShopRules.CheckUnlock(500, 120, owned: true));
        }

        [Test]
        public void ReasonsGoldCannotFix_ComeFirst()
        {
            Assert.AreEqual(ShopResult.Full, ShopRules.CheckItem(0, 15, have: 2, amount: 1, limit: 2));
            Assert.AreEqual(ShopResult.AlreadyOwned, ShopRules.CheckUnlock(0, 120, owned: true));
        }
    }
}
