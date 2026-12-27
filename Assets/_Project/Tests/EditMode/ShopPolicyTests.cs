using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Game.Combat;
using Game.Player;
using Game.Ship;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>`docs/POLICY.md`의 상점 표를 실제 규칙 코드와 에셋에 넣어 본다.</summary>
    public sealed class ShopPolicyTests
    {
        private const string Capsule = "Healing Capsule";
        private const string Yes = "O";
        private static readonly Regex RuleId = new Regex(@"^[A-Z]+-\d+$");

        private static IEnumerable<TestCaseData> BuyCases() => PolicyTable.Cases("SHOP-C");
        private static IEnumerable<TestCaseData> UnlockCases() => PolicyTable.Cases("SHOP-U");
        private static IEnumerable<TestCaseData> RefillCases() => PolicyTable.Cases("SHOP-R");

        // 칸: 사례, 규칙, 골드, 가격, 보유, 재고, 결과, 산 뒤 재고
        [TestCaseSource(nameof(BuyCases))]
        public void Buy(string[] row)
        {
            ShopProduct product = Product(Capsule);
            int have = int.Parse(row[4]);
            StockState stock = StockWith(product, int.Parse(row[5]));

            ShopResult result = ShopRules.CheckItem(int.Parse(row[2]), int.Parse(row[3]), StockRules.Left(stock, product.Stock, 0d));
            Assert.AreEqual(row[6], result.ToString());

            var bag = new Inventory(new[] { product.Item.CarryLimit });
            Assert.AreEqual(have, bag.Add(0, have), "사례만큼 들고 시작할 수 없음 (소지 상한?)");
            if (result == ShopResult.Ok)
            {
                stock = StockRules.Take(stock, product.Stock, product.RefillSeconds, 0d);
                Assert.AreEqual(product.Amount, bag.Add(0, product.Amount), "값을 냈는데 다 받지 못함");
            }
            Assert.AreEqual(int.Parse(row[7]), StockRules.Left(stock, product.Stock, 0d), "산 뒤 재고");
        }

        // 칸: 사례, 규칙, 골드, 가격, 이미 보유, 결과
        [TestCaseSource(nameof(UnlockCases))]
        public void BuyUnlock(string[] row) =>
            Assert.AreEqual(row[5], ShopRules.CheckUnlock(int.Parse(row[2]), int.Parse(row[3]), row[4] == Yes).ToString());

        // 칸: 사례, 규칙, 재고, 지난 시간, 결과 재고
        [TestCaseSource(nameof(RefillCases))]
        public void Refill(string[] row)
        {
            ShopProduct product = Product(Capsule);
            StockState stock = StockWith(product, int.Parse(row[2]));
            Assert.AreEqual(int.Parse(row[4]), StockRules.Left(stock, product.Stock, double.Parse(row[3])));
        }

        // 칸: 상품, 종류, 가격, 한 번에, 재고, 리필, 판매
        [Test]
        public void Products_MatchAsset()
        {
            ShopData shop = Load();
            for (int i = 0; i < shop.Count; i++)
            {
                ShopProduct p = shop.Get(i);
                string[] row = PolicyTable.Rows(c => c == p.DisplayName).Single(r => r.Length == 7); // 같은 이름이 HEAL 표에도 있다
                var asset = new[]
                {
                    p.DisplayName, p.IsUnlock ? "영구" : "소모품", p.Price.ToString(), p.Amount.ToString(),
                    p.HasStock ? p.Stock.ToString() : "-", p.HasStock ? p.RefillSeconds.ToString("0") : "-", p.OnSale ? Yes : "X",
                };
                CollectionAssert.AreEqual(row, asset, p.DisplayName);
            }
        }

        [Test]
        public void EveryAutomatedRule_HasTest_AndEveryTestPointsToRule()
        {
            string[][] rules = PolicyTable.Rows(c => RuleId.IsMatch(c)).ToArray();
            string[] ids = rules.Select(r => r[0]).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);

            var tested = new HashSet<string>(PolicyTable.Rows(c => Regex.IsMatch(c, @"^[A-Z]+-[A-Z]\d+$")).Select(r => r[1]));
            foreach (MethodInfo method in typeof(ShopPolicyTests).Assembly.GetTypes().SelectMany(t => t.GetMethods()))
                foreach (PolicyAttribute policy in method.GetCustomAttributes<PolicyAttribute>())
                    if (RuleId.IsMatch(policy.Id)) tested.Add(policy.Id);

            CollectionAssert.IsSubsetOf(tested, ids, "없는 규칙을 가리키는 사례나 테스트");
            string[] marked = rules.Where(r => r[2].Contains("✅")).Select(r => r[0]).ToArray();
            CollectionAssert.IsSubsetOf(marked, tested, "✅인데 테스트가 없음");
        }

        private static ShopData Load() => AssetDatabase.LoadAssetAtPath<ShopData>("Assets/_Project/Data/Ship/ShopData.asset");

        private static ShopProduct Product(string name)
        {
            ShopData shop = Load();
            return Enumerable.Range(0, shop.Count).Select(shop.Get).Single(p => p.DisplayName == name);
        }

        // 0초에 (가득 - left)개를 산 상태
        private static StockState StockWith(ShopProduct product, int left)
        {
            StockState s = default;
            for (int i = left; i < product.Stock; i++) s = StockRules.Take(s, product.Stock, product.RefillSeconds, 0d);
            return s;
        }
    }
}
