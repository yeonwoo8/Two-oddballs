using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>융합 판정 결과.</summary>
    public enum FusionRejectReason : byte
    {
        None,
        PartnerNotAiming,
        AngleTooSmall,   // 거의 평행(또는 정면으로 마주봄): 교차점이 너무 멀거나 불안정
        OutOfRange,      // 교차점이 누군가의 뒤쪽이거나 사거리 밖
    }

    /// <summary>조준선 하나 (XZ): 총구, 단위 방향, 사거리.</summary>
    public readonly struct AimLine
    {
        public readonly float2 Origin;
        public readonly float2 Direction;
        public readonly float Range;

        public AimLine(float2 origin, float2 direction, float range)
        {
            Origin = origin;
            Direction = direction;
            Range = range;
        }
    }

    /// <summary>
    /// 융합 교차 판정: 두 조준선(반직선)이 각자 사거리 안에서, 최소 각도 이상으로 만나는가.
    /// 날아가는 탄끼리가 아니라 "쏘기 전 의도(조준선)"로 판정해 예측 탄과 서버 탄의 시간차 문제를 피한다.
    /// 실행: 판정은 서버, 같은 계산으로 클라는 교차 미리보기. 순수 C#.
    /// </summary>
    public static class FusionRules
    {
        public static FusionRejectReason TryCross(in AimLine a, in AimLine b, float minAngleDegrees, out float2 point)
        {
            point = float2.zero;
            float denominator = Cross(a.Direction, b.Direction); // = sin(두 방향 사이 각)
            if (math.abs(denominator) < math.sin(math.radians(minAngleDegrees))) return FusionRejectReason.AngleTooSmall;

            float2 between = b.Origin - a.Origin;
            float t = Cross(between, b.Direction) / denominator; // a 위 거리
            float s = Cross(between, a.Direction) / denominator; // b 위 거리
            if (t < 0f || t > a.Range || s < 0f || s > b.Range) return FusionRejectReason.OutOfRange;

            point = a.Origin + a.Direction * t;
            return FusionRejectReason.None;
        }

        private static float Cross(float2 u, float2 v) => u.x * v.y - u.y * v.x;
    }

    /// <summary>조준 방향을 2바이트로 (0~65535 = 0~360°). 표시용 조준선 전송량을 줄인다. 오차 약 0.0055°.</summary>
    public static class AimAngleCodec
    {
        private const float Scale = 65536f / (2f * math.PI);

        public static ushort Encode(float2 direction)
        {
            float angle = math.atan2(direction.y, direction.x);
            if (angle < 0f) angle += 2f * math.PI;
            return (ushort)((int)math.round(angle * Scale) & 0xFFFF);
        }

        public static float2 Decode(ushort encoded)
        {
            math.sincos(encoded / Scale, out float sin, out float cos);
            return new float2(cos, sin);
        }
    }
}
