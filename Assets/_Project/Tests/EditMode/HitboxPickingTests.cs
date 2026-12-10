using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public sealed class HitboxPickingTests
    {
        private static int Pick(ulong[] owners, AimZone[] zones, float[] distances, out AimZone zone) =>
            HitboxPicking.Pick(owners, zones, distances, owners.Length, out zone);

        [Test]
        public void NothingHit_None()
        {
            Assert.AreEqual(-1, HitboxPicking.Pick(new ulong[4], new AimZone[4], new float[4], 0, out AimZone zone));
            Assert.AreEqual(AimZone.None, zone);
        }

        [Test]
        public void OnlyBody_IsBody()
        {
            Assert.AreEqual(0, Pick(new ulong[] { 7 }, new[] { AimZone.Body }, new[] { 10f }, out AimZone zone));
            Assert.AreEqual(AimZone.Body, zone);
        }

        [Test]
        public void BodyNearerThanOwnHead_StillHead()
        {
            // 위에서 비스듬히: 몸통 윗부분을 먼저 지나고 같은 몬스터의 머리도 지남 → 머리
            int i = Pick(new ulong[] { 7, 7 }, new[] { AimZone.Body, AimZone.Head }, new[] { 10f, 10.4f }, out AimZone zone);
            Assert.AreEqual(1, i);
            Assert.AreEqual(AimZone.Head, zone);
        }

        [Test]
        public void NearerMonsterWins_EvenIfFartherOneIsHead()
        {
            // 앞 몬스터 몸통이 가리고, 뒤 몬스터 머리에도 닿음 → 앞 몬스터 몸통
            int i = Pick(new ulong[] { 8, 7 }, new[] { AimZone.Head, AimZone.Body }, new[] { 12f, 10f }, out AimZone zone);
            Assert.AreEqual(1, i);
            Assert.AreEqual(AimZone.Body, zone);
        }

        [Test]
        public void OrderDoesNotMatter()
        {
            // RaycastNonAlloc 결과는 정렬돼 있지 않다
            int a = Pick(new ulong[] { 7, 8, 7 }, new[] { AimZone.Head, AimZone.Body, AimZone.Body }, new[] { 10.4f, 15f, 10f }, out AimZone za);
            int b = Pick(new ulong[] { 8, 7, 7 }, new[] { AimZone.Body, AimZone.Body, AimZone.Head }, new[] { 15f, 10f, 10.4f }, out AimZone zb);
            Assert.AreEqual(AimZone.Head, za);
            Assert.AreEqual(AimZone.Head, zb);
            Assert.AreEqual(0, a);
            Assert.AreEqual(2, b);
        }

        [Test]
        public void Headshot_OnlyWhenSameTarget()
        {
            Assert.IsTrue(HeadshotRules.IsHeadshot(7, 7));
            Assert.IsFalse(HeadshotRules.IsHeadshot(7, 8), "앞의 다른 몬스터가 대신 맞으면 일반");
            Assert.IsFalse(HeadshotRules.IsHeadshot(0, 0), "머리를 안 노렸으면 일반");
        }

        [Test]
        public void HeadshotDamage_Multiplies()
        {
            Assert.AreEqual(20, HeadshotRules.Damage(10, 2f, true));
            Assert.AreEqual(10, HeadshotRules.Damage(10, 2f, false));
            Assert.AreEqual(10, HeadshotRules.Damage(10, 0.5f, true), "배율이 1보다 작아도 기본 피해 아래로는 안 내려감");
        }
    }
}
