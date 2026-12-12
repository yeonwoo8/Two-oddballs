using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 앞이 단단한 몬스터: 정면 부채꼴 안에서 맞은 탄은 피해가 줄고, 그 밖(옆·등)은 그대로.
    /// 탄이 몸(원)에 닿은 자리로 판단하므로 쏜 사람 위치를 따로 보낼 필요가 없다.
    /// 실행: 판정 서버, 튕김 연출 모두 (같은 계산). 순수 C#.
    /// </summary>
    public static class FrontArmorRules
    {
        /// <summary>닿은 자리가 정면 부채꼴 안인가.</summary>
        /// <param name="facing">몬스터가 보는 방향 (XZ 단위 벡터).</param>
        /// <param name="halfAngleDegrees">정면에서 좌우로 이 각도까지. 0 이하면 갑옷 없음.</param>
        public static bool IsFront(float2 facing, float2 center, float2 hitPoint, float halfAngleDegrees)
        {
            if (halfAngleDegrees <= 0f) return false;
            float2 toHit = hitPoint - center;
            if (math.lengthsq(toHit) < 1e-8f) return false;
            return math.dot(facing, math.normalize(toHit)) >= math.cos(math.radians(halfAngleDegrees));
        }

        /// <summary>정면이면 줄인 피해 (반올림, 최소 1). reduction 0.7 = 70% 감소.</summary>
        public static int Damage(int damage, float reduction, bool front)
        {
            if (!front || damage <= 0) return damage;
            return math.max(1, (int)math.round(damage * (1f - math.saturate(reduction))));
        }
    }
}
