using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>커서가 몬스터의 어느 부위를 가리키나.</summary>
    public enum AimZone : byte
    {
        None = 0,
        Body = 1,
        Head = 2,
    }

    /// <summary>
    /// 커서 광선이 닿은 히트박스들 중 무엇을 고를지 (순수 규칙). 광선 자체는 <c>Physics.Raycast</c>가 쏘고,
    /// 여기는 "여러 개에 닿았을 때" 규칙만 정한다 → 물리 없이 테스트한다.
    ///   1) 카메라에서 가장 가까운 히트박스의 몬스터를 고른다 (화면에서 앞에 보이는 몬스터).
    ///   2) 그 몬스터의 머리에도 광선이 닿았으면 머리 (위에서 비스듬히 보면 몸통 윗부분과 머리를 함께 지나기 쉽다).
    /// 실행: 소유자 (조준).
    /// </summary>
    public static class HitboxPicking
    {
        /// <summary>
        /// 광선이 닿은 히트박스 <paramref name="count"/>개 (몬스터 번호, 부위, 거리)에서 고른다.
        /// 고른 히트박스의 번호를 돌려준다 (없으면 -1). 순서는 상관없다 (<c>RaycastNonAlloc</c> 결과는 정렬돼 있지 않다).
        /// </summary>
        public static int Pick(ulong[] owners, AimZone[] zones, float[] distances, int count, out AimZone zone)
        {
            zone = AimZone.None;
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (zones[i] == AimZone.None || distances[i] >= best) continue;
                best = distances[i];
                nearest = i;
            }
            if (nearest < 0) return -1;

            zone = zones[nearest];
            if (zone == AimZone.Head) return nearest;
            ulong owner = owners[nearest];
            for (int i = 0; i < count; i++)
            {
                if (owners[i] != owner || zones[i] != AimZone.Head) continue;
                zone = AimZone.Head;
                return i;
            }
            return nearest;
        }
    }

    /// <summary>헤드샷 판정 (서버 시뮬레이션이 정답).</summary>
    public static class HeadshotRules
    {
        /// <summary>
        /// 머리를 노린 몬스터(<paramref name="aimedHeadTarget"/>, 없으면 0)가 실제로 맞은 몬스터와 같을 때만 헤드샷.
        /// 앞의 다른 몬스터가 대신 맞으면 일반 피해.
        /// </summary>
        public static bool IsHeadshot(ulong aimedHeadTarget, ulong hitTarget) => aimedHeadTarget != 0 && aimedHeadTarget == hitTarget;

        /// <summary>헤드샷이면 배율을 곱한 피해 (반올림, 최소 기본 피해).</summary>
        public static int Damage(int baseDamage, float multiplier, bool headshot) =>
            headshot ? math.max(baseDamage, (int)math.round(baseDamage * multiplier)) : baseDamage;
    }
}
