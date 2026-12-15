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

        // ---- 인벤토리 ----

        [Test]
        public void Inventory_SameItem_AddsUp()
        {
            var inv = new Inventory(2);
            Assert.AreEqual(3, inv.Add(Gold, 3));
            Assert.AreEqual(2, inv.Add(Gold, 2));
            Assert.AreEqual(5, inv.Count(Gold));
            Assert.AreEqual(0, inv.Count(Gem), "다른 종류는 그대로");
        }

        [Test]
        public void Inventory_HasNoLimit()
        {
            var inv = new Inventory(2);
            for (int i = 0; i < 1000; i++) Assert.AreEqual(30, inv.Add(Gem, 30));
            Assert.AreEqual(30000, inv.Count(Gem));
        }

        [Test]
        public void Inventory_UnknownItemOrBadCount_IsIgnored()
        {
            var inv = new Inventory(2);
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
            var inv = new Inventory(2);
            inv.Add(Gold, 12);
            inv.Add(Gem, 2);
            inv.Clear();
            Assert.AreEqual(0, inv.Count(Gold));
            Assert.AreEqual(0, inv.Count(Gem));
        }

        [Test]
        public void Inventory_Remove_AllOrNothing()
        {
            var inv = new Inventory(2);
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
