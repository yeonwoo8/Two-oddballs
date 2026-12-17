using Game.Player;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class DeferredDamageTests
    {
        [Test]
        public void NotDueYet_StaysQueued()
        {
            var q = new DeferredDamage();
            Assert.IsTrue(q.TryAdd(10.0, 10.3, 10));
            Assert.IsFalse(q.TryTakeDue(10.29, out _, out _));
            Assert.AreEqual(1, q.Count);
        }

        [Test]
        public void Due_ComesOutInOrder_WithStrikeTime()
        {
            var q = new DeferredDamage();
            q.TryAdd(10.0, 10.3, 10);
            q.TryAdd(10.1, 10.4, 25);
            Assert.IsTrue(q.TryTakeDue(10.5, out double s1, out int a1));
            Assert.IsTrue(q.TryTakeDue(10.5, out double s2, out int a2));
            Assert.IsFalse(q.TryTakeDue(10.5, out _, out _));
            Assert.AreEqual(10.0, s1);
            Assert.AreEqual(10, a1);
            Assert.AreEqual(10.1, s2);
            Assert.AreEqual(25, a2);
        }

        [Test]
        public void Full_RefusesAdd_AndWrapsAfterTaking()
        {
            var q = new DeferredDamage(2);
            Assert.IsTrue(q.TryAdd(1, 1, 1));
            Assert.IsTrue(q.TryAdd(2, 2, 2));
            Assert.IsFalse(q.TryAdd(3, 3, 3), "가득 차면 호출하는 쪽이 바로 판정");
            q.TryTakeDue(5, out _, out _);
            Assert.IsTrue(q.TryAdd(3, 3, 3));
            q.TryTakeDue(5, out _, out int a);
            Assert.AreEqual(2, a);
            q.TryTakeDue(5, out _, out a);
            Assert.AreEqual(3, a);
        }

        [Test]
        public void Clear_DropsAll()
        {
            var q = new DeferredDamage();
            q.TryAdd(1, 1, 1);
            q.Clear();
            Assert.AreEqual(0, q.Count);
            Assert.IsFalse(q.TryTakeDue(9, out _, out _));
        }
    }
}
