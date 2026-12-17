using Game.Combat;
using Game.Player;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public sealed class LootRulesTests
    {
        private const int Gold = 0;
        private const int Gem = 1;
        private const int GemLimit = 100;

        private static Inventory NewInventory() => new Inventory(new[] { 0, GemLimit });

        // ---- 인벤토리 ----

        [Test]
        public void Inventory_SameItem_AddsUp()
        {
            Inventory inv = NewInventory();
            Assert.AreEqual(3, inv.Add(Gold, 3));
            Assert.AreEqual(2, inv.Add(Gold, 2));
            Assert.AreEqual(5, inv.Count(Gold));
            Assert.AreEqual(0, inv.Count(Gem), "다른 종류는 그대로");
        }

        [Test]
        public void Inventory_StopsAtLimit_PerItem()
        {
            Inventory inv = NewInventory();
            Assert.AreEqual(90, inv.Add(Gem, 90));
            Assert.AreEqual(10, inv.Add(Gem, 30), "들어갈 만큼만");
            Assert.AreEqual(0, inv.Add(Gem, 1), "가득 참");
            Assert.AreEqual(GemLimit, inv.Count(Gem));
            Assert.AreEqual(5000, inv.Add(Gold, 5000), "골드는 상한이 없고 보석 자리와 무관");
            Assert.IsTrue(inv.TryRemove(Gem, 40));
            Assert.AreEqual(40, inv.Add(Gem, 99), "꺼낸 만큼 다시 들어간다");
        }

        [TestCase(0, 100, BagLevel.Low)]
        [TestCase(49, 100, BagLevel.Low)]
        [TestCase(50, 100, BagLevel.Half)]
        [TestCase(79, 100, BagLevel.Half)]
        [TestCase(80, 100, BagLevel.High)]
        [TestCase(99, 100, BagLevel.High)]
        [TestCase(100, 100, BagLevel.Full)]
        [TestCase(199, 200, BagLevel.High)]
        [TestCase(5000, 0, BagLevel.Low)]
        public void Bag_Level(int count, int limit, BagLevel expected)
        {
            Assert.AreEqual(expected, BagRules.Level(count, limit, 50, 80));
        }

        [Test]
        public void Drop_OnlyAliveOnPlanet_AndNeverMoreThanHeld()
        {
            Assert.IsTrue(DropRules.CanDrop(PlayerPlace.OnPlanet, false));
            Assert.IsFalse(DropRules.CanDrop(PlayerPlace.OnPlanet, true));
            Assert.IsFalse(DropRules.CanDrop(PlayerPlace.InShip, false));
            Assert.AreEqual(10, DropRules.Amount(24, 10));
            Assert.AreEqual(4, DropRules.Amount(4, 10));
            Assert.AreEqual(0, DropRules.Amount(0, 10));
        }

        [Test]
        public void HoldRepeat_FiresOnPress_ThenRepeatsAfterDelay()
        {
            var repeat = new HoldRepeat();
            Assert.IsTrue(repeat.Step(true, 0.02f, 0.35f, 0.1f), "누르는 순간");
            Assert.IsFalse(repeat.Step(true, 0.3f, 0.35f, 0.1f));
            Assert.IsTrue(repeat.Step(true, 0.1f, 0.35f, 0.1f));
            Assert.IsFalse(repeat.Step(true, 0.05f, 0.35f, 0.1f));
            Assert.IsTrue(repeat.Step(true, 5f, 0.35f, 0.1f), "오래 멈췄다 와도 한 번만");
            Assert.IsFalse(repeat.Step(true, 0.01f, 0.35f, 0.1f));
            Assert.IsFalse(repeat.Step(false, 0.1f, 0.35f, 0.1f));
            Assert.IsTrue(repeat.Step(true, 0.01f, 0.35f, 0.1f), "다시 누르면 바로");
        }

        [Test]
        public void Heal_StopsAtMax_AndDoesNothingWhenFullOrDead()
        {
            var health = new Health(100);
            Assert.AreEqual(0, health.Heal(40), "가득 차 있으면 안 쓰인다");
            health.ApplyDamage(70);
            Assert.AreEqual(40, health.Heal(40));
            Assert.AreEqual(30, health.Heal(40), "최대 체력까지만");
            Assert.AreEqual(100, health.Current);
            health.ApplyDamage(100);
            Assert.AreEqual(0, health.Heal(40), "죽은 뒤에는 살아나지 않는다");
            Assert.AreEqual(0, health.Current);
        }

        [Test]
        public void Bag_LidPop_OpensAndCloses()
        {
            Assert.AreEqual(0f, BagRules.LidPop(0f, 0.4f));
            Assert.Greater(BagRules.LidPop(0.13f, 0.4f), 0.95f);
            Assert.AreEqual(0f, BagRules.LidPop(0.4f, 0.4f));
            Assert.AreEqual(0f, BagRules.LidPop(1f, 0.4f));
        }

        [Test]
        public void Inventory_UnknownItemOrBadCount_IsIgnored()
        {
            Inventory inv = NewInventory();
            Assert.AreEqual(0, inv.Add(-1, 3));
            Assert.AreEqual(0, inv.Add(2, 3));
            Assert.AreEqual(0, inv.Add(Gold, 0));
            Assert.AreEqual(0, inv.Add(Gold, -5));
            Assert.AreEqual(0, inv.Count(2));
            Assert.IsFalse(inv.TryRemove(2, 1));
        }

        [Test]
        public void Inventory_Clear_EmptiesAll()
        {
            Inventory inv = NewInventory();
            inv.Add(Gold, 12);
            inv.Add(Gem, 2);
            inv.Clear();
            Assert.AreEqual(0, inv.Count(Gold));
            Assert.AreEqual(0, inv.Count(Gem));
        }

        [Test]
        public void Inventory_Remove_AllOrNothing()
        {
            Inventory inv = NewInventory();
            inv.Add(Gold, 35);
            Assert.IsFalse(inv.TryRemove(Gold, 36));
            Assert.AreEqual(35, inv.Count(Gold));
            Assert.IsTrue(inv.TryRemove(Gold, 10));
            Assert.AreEqual(25, inv.Count(Gold));
        }

        // ---- 드롭 추첨 ----

        private static readonly DropEntry[] BlobTable =
        {
            new DropEntry(Gold, 1f, 1, 3),
            new DropEntry(Gem, 0.3f, 1, 1),
        };

        [Test]
        public void Drop_AlwaysEntry_AlwaysDrops_InRange()
        {
            var rng = new Random(12345);
            var results = new DropResult[4];
            for (int i = 0; i < 500; i++)
            {
                int n = DropRoller.Roll(BlobTable, ref rng, results);
                Assert.GreaterOrEqual(n, 1);
                Assert.AreEqual(Gold, results[0].ItemId);
                Assert.That(results[0].Count, Is.InRange(1, 3));
            }
        }

        [Test]
        public void Drop_ZeroChance_NeverDrops()
        {
            var table = new[] { new DropEntry(Gem, 0f, 1, 5) };
            var rng = new Random(7);
            var results = new DropResult[4];
            for (int i = 0; i < 500; i++) Assert.AreEqual(0, DropRoller.Roll(table, ref rng, results));
        }

        [Test]
        public void Drop_ThirtyPercent_RoughlyThirtyPercent_AndCanComeWithGold()
        {
            var rng = new Random(99);
            var results = new DropResult[4];
            int both = 0;
            const int Trials = 10000;
            for (int i = 0; i < Trials; i++)
                if (DropRoller.Roll(BlobTable, ref rng, results) == 2) both++;
            Assert.That(both / (float)Trials, Is.InRange(0.27f, 0.33f));
        }

        [Test]
        public void Drop_SameSeed_SameResult()
        {
            var a = new Random(2024);
            var b = new Random(2024);
            var ra = new DropResult[4];
            var rb = new DropResult[4];
            for (int i = 0; i < 100; i++)
            {
                int na = DropRoller.Roll(BlobTable, ref a, ra);
                int nb = DropRoller.Roll(BlobTable, ref b, rb);
                Assert.AreEqual(na, nb);
                for (int k = 0; k < na; k++)
                {
                    Assert.AreEqual(ra[k].ItemId, rb[k].ItemId);
                    Assert.AreEqual(ra[k].Count, rb[k].Count);
                }
            }
        }

        // ---- 뭉치 모양 단계 ----

        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 1)]
        [TestCase(5, 1)]
        [TestCase(6, 2)]
        [TestCase(30, 2)]
        public void PileTier_PicksByCount(int count, int expected)
        {
            Assert.AreEqual(expected, PileTierRules.Pick(count, new[] { 1, 3, 6 }));
        }
    }
}
