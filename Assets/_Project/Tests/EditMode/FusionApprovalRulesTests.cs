using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class FusionApprovalRulesTests
    {
        private const float Hold = 0.15f;
        private const float Eps = 0.1f;

        private static bool Step(ref FusionApproval a, ref uint lastId, bool valid, double now, float2 point = default) =>
            FusionApprovalRules.Update(ref a, valid, point, now, Hold, Eps, ref lastId);

        [Test]
        public void NewlyValid_GetsNewId_ThenKeepsIt()
        {
            var a = new FusionApproval();
            uint lastId = 0;
            Assert.IsTrue(Step(ref a, ref lastId, true, 1.0, new float2(5, 5)), "승인 생김 → 동기화");
            Assert.IsTrue(a.Active);
            Assert.AreEqual(1u, a.Id);

            Assert.IsFalse(Step(ref a, ref lastId, true, 1.05, new float2(5.05f, 5)), "같은 승인, 교차점 거의 그대로 → 보낼 것 없음");
            Assert.AreEqual(1u, a.Id, "같은 승인 안에서는 번호 유지");

            Assert.IsTrue(Step(ref a, ref lastId, true, 1.1, new float2(6, 5)), "교차점이 움직이면 갱신");
            Assert.AreEqual(1u, a.Id);
        }

        [Test]
        public void BrokenBriefly_HeldWithinHoldTime_ThenRevoked()
        {
            var a = new FusionApproval();
            uint lastId = 0;
            Step(ref a, ref lastId, true, 1.0);
            Assert.IsFalse(Step(ref a, ref lastId, false, 1.1), "0.1초 흔들림: 유지");
            Assert.IsTrue(a.Active);
            Assert.IsTrue(Step(ref a, ref lastId, false, 1.2), "0.15초 넘음: 취소");
            Assert.IsFalse(a.Active);
        }

        [Test]
        public void RegainedAfterRevoke_GetsNewId()
        {
            var a = new FusionApproval();
            uint lastId = 0;
            Step(ref a, ref lastId, true, 1.0);
            Step(ref a, ref lastId, false, 2.0);
            Step(ref a, ref lastId, true, 3.0);
            Assert.AreEqual(2u, a.Id, "옛 번호로 온 늦은 요청이 새 승인을 쓰지 못하게");
        }

        [Test]
        public void SameId_ConsumedOnlyOnce()
        {
            var a = new FusionApproval();
            uint lastId = 0;
            Step(ref a, ref lastId, true, 1.0);
            Assert.IsTrue(FusionApprovalRules.TryConsume(ref a, 1u));
            Assert.IsFalse(FusionApprovalRules.TryConsume(ref a, 1u), "둘이 동시에 눌러도 한 번만");
        }

        [Test]
        public void WrongOrStaleOrZeroId_Rejected()
        {
            var a = new FusionApproval();
            uint lastId = 0;
            Step(ref a, ref lastId, true, 1.0);
            Assert.IsFalse(FusionApprovalRules.TryConsume(ref a, 0u), "번호 없음");
            Assert.IsFalse(FusionApprovalRules.TryConsume(ref a, 7u), "다른 번호");

            Step(ref a, ref lastId, false, 2.0);                 // 취소
            Assert.IsFalse(FusionApprovalRules.TryConsume(ref a, 1u), "취소된 승인");
        }

        [Test]
        public void CheckFire_AnyFailure_LeavesApprovalUntouched()
        {
            // 게이지 부족 등으로 거부되면 번호가 그대로 살아 있어야 한다 (고리만 사라지고 구체는 없는 상태 방지)
            var a = new FusionApproval();
            uint lastId = 0;
            Step(ref a, ref lastId, true, 1.0);

            Assert.AreEqual(FusionFireReject.GaugeNotFull, FusionApprovalRules.CheckFire(a, 1u, true, true, gaugeFull: false, orbActive: false));
            Assert.AreEqual(FusionFireReject.NotApproved, FusionApprovalRules.CheckFire(a, 1u, shooterIsApproved: false, true, true, false));
            Assert.AreEqual(FusionFireReject.NotAiming, FusionApprovalRules.CheckFire(a, 1u, true, shooterIsAiming: false, true, false));
            Assert.AreEqual(FusionFireReject.OrbActive, FusionApprovalRules.CheckFire(a, 1u, true, true, true, orbActive: true));
            Assert.AreEqual(FusionFireReject.InvalidId, FusionApprovalRules.CheckFire(a, 9u, true, true, true, false));
            Assert.IsTrue(a.Active, "확인만 했으므로 승인 유지");
            Assert.IsTrue(FusionApprovalRules.CanConsume(a, 1u));

            Assert.AreEqual(FusionFireReject.None, FusionApprovalRules.CheckFire(a, 1u, true, true, true, false));
        }

        [Test]
        public void ConsumeDuringHold_Allowed()
        {
            // 교차가 막 흔들린 순간 눌렀어도 유지 시간 안이면 성공 (보여 준 고리를 믿게)
            var a = new FusionApproval();
            uint lastId = 0;
            Step(ref a, ref lastId, true, 1.0);
            Step(ref a, ref lastId, false, 1.1);
            Assert.IsTrue(FusionApprovalRules.TryConsume(ref a, 1u));
        }
    }
}
