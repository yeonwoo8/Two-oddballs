using Game.Combat;
using Game.Player;
using Game.Ship;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>상점 에셋 검증: 카탈로그에 없는 아이템이나 이름 없는 상품은 플레이해 봐야 드러난다.</summary>
    public sealed class ShopDataTests
    {
        private ShopData _shop;
        private ItemCatalog _catalog;

        [OneTimeSetUp]
        public void Load()
        {
            _shop = AssetDatabase.LoadAssetAtPath<ShopData>("Assets/_Project/Data/Ship/ShopData.asset");
            _catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Data/Items/ItemCatalog.asset");
        }

        [Test]
        public void Currency_IsInCatalog() => Assert.GreaterOrEqual(_catalog.IdOf(_shop.Currency), 0);

        [Test]
        public void Products_AreComplete()
        {
            Assert.Greater(_shop.Count, 0);
            for (int i = 0; i < _shop.Count; i++)
            {
                ShopProduct p = _shop.Get(i);
                Assert.IsNotEmpty(p.DisplayName, $"{i}번 이름");
                Assert.Greater(p.Price, 0, $"{i}번 가격");
                if (p.IsUnlock) continue;
                int id = _catalog.IdOf(p.Item);
                Assert.GreaterOrEqual(id, 0, $"{i}번 아이템이 카탈로그에 없음");
                Assert.AreEqual(0, p.Item.CarryLimit, $"{i}번은 소지 상한이 있어 값만 내고 못 받을 수 있음 (SHOP-04)");
            }
        }

        [Test, Policy("SHOP-19")]
        public void Unlocks_HaveNoStock()
        {
            for (int i = 0; i < _shop.Count; i++)
                if (_shop.Get(i).IsUnlock) Assert.IsFalse(_shop.Get(i).HasStock, $"{i}번");
        }

        [Test, Policy("SHOP-24")]
        public void StartGold_BuysTwoCapsules_AndNothingElseIsGiven()
        {
            Assert.AreEqual(30, _shop.Currency.StartAmount);
            for (int i = 0; i < _catalog.Count; i++)
                if (_catalog.Get(i) != _shop.Currency) Assert.AreEqual(0, _catalog.Get(i).StartAmount, _catalog.Get(i).name);
        }

        [Test]
        public void OutOfRangeIndex_IsNull()
        {
            Assert.IsNull(_shop.Get(-1));
            Assert.IsNull(_shop.Get(_shop.Count));
        }

        [Test]
        public void MagnetPet_IsNotSold_UntilItWorks()
        {
            // 펫 기능(상점 3단계)을 만들면 판매를 켜고 이 테스트를 지운다
            for (int i = 0; i < _shop.Count; i++)
                if (_shop.Get(i).Unlock == PlayerUnlock.MagnetPet) Assert.IsFalse(_shop.Get(i).OnSale);
        }
    }
}
