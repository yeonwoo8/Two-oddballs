using Game.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace Game.Tests.EditMode
{
    public class FusionRulesTests
    {
        private const float Eps = 1e-3f;
        private const float MinAngle = 20f;
        private const float Range = 26f;

        private static AimLine Line(float2 origin, float2 direction) => new AimLine(origin, math.normalize(direction), Range);

        [Test]
        public void Crossing_FindsPoint()
        {
            // A는 (0,0)에서 +X, B는 (10,-10)에서 +Z → (10,0)에서 만남
            var r = FusionRules.TryCross(Line(float2.zero, new float2(1, 0)), Line(new float2(10, -10), new float2(0, 1)), MinAngle, out float2 p);
            Assert.AreEqual(FusionRejectReason.None, r);
            Assert.AreEqual(10f, p.x, Eps);
            Assert.AreEqual(0f, p.y, Eps);
        }

        [Test]
        public void NearlyParallel_OrHeadOn_Rejected()
        {
            var a = Line(float2.zero, new float2(1, 0));
            Assert.AreEqual(FusionRejectReason.AngleTooSmall,
                FusionRules.TryCross(a, Line(new float2(0, 3), new float2(1, 0.1f)), MinAngle, out _), "거의 평행");
            Assert.AreEqual(FusionRejectReason.AngleTooSmall,
                FusionRules.TryCross(a, Line(new float2(10, 0.5f), new float2(-1, 0)), MinAngle, out _), "정면으로 마주봄");
        }

        [Test]
        public void JustAboveMinAngle_Accepted()
        {
            float2 dir = new float2(math.cos(math.radians(21f)), math.sin(math.radians(21f)));
            var r = FusionRules.TryCross(Line(float2.zero, new float2(1, 0)), Line(new float2(5, -3), dir), MinAngle, out _);
            Assert.AreEqual(FusionRejectReason.None, r);
        }

        [Test]
        public void CrossingBehindSomeone_OrBeyondRange_Rejected()
        {
            // 교차점이 A의 뒤쪽
            Assert.AreEqual(FusionRejectReason.OutOfRange,
                FusionRules.TryCross(Line(float2.zero, new float2(1, 0)), Line(new float2(-10, -10), new float2(0, 1)), MinAngle, out _));
            // 교차점이 A 사거리(26m) 밖
            Assert.AreEqual(FusionRejectReason.OutOfRange,
                FusionRules.TryCross(Line(float2.zero, new float2(1, 0)), Line(new float2(30, -5), new float2(0, 1)), MinAngle, out _));
        }

        [Test]
        public void Symmetric_SameCrossingPointEitherOrder()
        {
            var a = Line(new float2(-4, 0), new float2(1, 1));
            var b = Line(new float2(4, 0), new float2(-1, 1));
            FusionRules.TryCross(a, b, MinAngle, out float2 p1);
            FusionRules.TryCross(b, a, MinAngle, out float2 p2);
            Assert.AreEqual(p1.x, p2.x, Eps);
            Assert.AreEqual(p1.y, p2.y, Eps);
            Assert.AreEqual(4f, p1.y, Eps);
        }

        [Test]
        public void AngleCodec_RoundTrip_SmallError()
        {
            for (int deg = 0; deg < 360; deg += 7)
            {
                float2 dir = new float2(math.cos(math.radians(deg)), math.sin(math.radians(deg)));
                float2 back = AimAngleCodec.Decode(AimAngleCodec.Encode(dir));
                // acos는 두 방향이 거의 같을 때(dot≈1) float 정밀도가 무너져 오차를 부풀린다 → atan2(외적, 내적)로 잰다
                float cross = dir.x * back.y - dir.y * back.x;
                float errorDeg = math.degrees(math.abs(math.atan2(cross, math.dot(dir, back))));
                Assert.Less(errorDeg, 0.01f, $"{deg}°");
            }
        }
    }
}
