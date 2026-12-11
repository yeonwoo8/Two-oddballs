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
        public void Inventory_SameItem_StacksInOneSlot()
        {
            var inv = new Inventory(10);
            Assert.AreEqual(3, inv.TryAdd(Gold, 3, 30));
            Assert.AreEqual(2, inv.TryAdd(Gold, 2, 30));
            Assert.AreEqual(5, inv.Count(Gold));
            Assert.AreEqual(5, inv.GetSlot(0).Count);
            Assert.AreEqual(Inventory.EmptyItem, inv.GetSlot(1).ItemId);
        }

        [Test]
        public void Inventory_OverStack_SpillsToNextSlot()
        {
            var inv = new Inventory(10);
            inv.TryAdd(Gold, 28, 30);
            Assert.AreEqual(5, inv.TryAdd(Gold, 5, 30));
            Assert.AreEqual(30, inv.GetSlot(0).Count);
            Assert.AreEqual(Gold, inv.GetSlot(1).ItemId);
            Assert.AreEqual(3, inv.GetSlot(1).Count);
        }

        [Test]
        public void Inventory_DifferentItems_UseSeparateSlots()
        {
            var inv = new Inventory(10);
            inv.TryAdd(Gold, 3, 30);
            inv.TryAdd(Gem, 1, 30);
            Assert.AreEqual(Gem, inv.GetSlot(1).ItemId);
            Assert.AreEqual(1, inv.Count(Gem));
        }

        [Test]
        public void Inventory_Full_AddsOnlyWhatFits()
        {
            var inv = new Inventory(2);
            inv.TryAdd(Gem, 30, 30);
            inv.TryAdd(Gold, 25, 30);
            Assert.AreEqual(5, inv.TryAdd(Gold, 8, 30), "남은 5칸분만");
            Assert.AreEqual(0, inv.TryAdd(Gold, 1, 30));
            Assert.AreEqual(30, inv.Count(Gold));
        }

        [Test]
        public void Inventory_Clear_EmptiesAll()
        {
            var inv = new Inventory(10);
            inv.TryAdd(Gold, 12, 30);
            inv.TryAdd(Gem, 2, 30);
            inv.Clear();
            Assert.AreEqual(0, inv.Count(Gold));
            Assert.AreEqual(0, inv.Count(Gem));
            Assert.AreEqual(Inventory.EmptyItem, inv.GetSlot(0).ItemId);
        }

        [Test]
        public void Inventory_Remove_AllOrNothing()
        {
            var inv = new Inventory(10);
            inv.TryAdd(Gold, 35, 30); // 30 + 5
            Assert.IsFalse(inv.TryRemove(Gold, 36));
            Assert.AreEqual(35, inv.Count(Gold));
            Assert.IsTrue(inv.TryRemove(Gold, 10));
            Assert.AreEqual(25, inv.Count(Gold));
            Assert.AreEqual(Inventory.EmptyItem, inv.GetSlot(1).ItemId, "뒤 칸부터 비운다");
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
