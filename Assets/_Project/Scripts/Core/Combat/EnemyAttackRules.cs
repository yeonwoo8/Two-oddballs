using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>몬스터 공격 단계.</summary>
    public enum AttackPhase : byte
    {
        /// <summary>공격할 수 있음 (대상이 범위에 들어오면 예고 시작).</summary>
        Ready = 0,
        /// <summary>예고 중 (몸을 뒤로 젖힘). 끝나는 순간 한 번 친다.</summary>
        Windup = 1,
        /// <summary>친 뒤 쉬는 중.</summary>
        Recover = 2,
    }

    /// <summary>이번 갱신에서 일어난 일.</summary>
    public enum AttackEvent : byte
    {
        None = 0,
        WindupStarted = 1,
        /// <summary>예고가 끝남 → 지금 공격 범위 안의 플레이어에게 피해 한 번.</summary>
        Strike = 2,
    }

    /// <summary>몬스터 한 마리의 공격 상태. 시각만 담는다 (프레임 수와 무관).</summary>
    public struct EnemyAttackState
    {
        public AttackPhase Phase;
        /// <summary>지금 단계가 끝나는 서버 시각.</summary>
        public double PhaseEndsAt;
    }

    /// <summary>공격 수치 (<c>EnemyData</c>에서 만든다).</summary>
    public readonly struct EnemyAttackParams
    {
        public readonly float Range;
        public readonly float WindupSeconds;
        public readonly float RecoverSeconds;
        public readonly int Damage;

        public EnemyAttackParams(float range, float windupSeconds, float recoverSeconds, int damage)
        {
            Range = range;
            WindupSeconds = windupSeconds;
            RecoverSeconds = recoverSeconds;
            Damage = damage;
        }
    }

    /// <summary>
    /// 예고 후 근접 공격: 대상이 범위에 들어오면 예고 → 예고가 끝나는 순간 한 번 친다 → 쉬기 → 다시 준비.
    /// 칠 때 범위 밖으로 빠져나갔으면 맞지 않는다 (예고를 보고 피할 수 있게). 계속 붙어 있으면 다음 공격도 예고부터.
    /// 몸이 닿아 있어도 피해는 치는 순간에만 들어간다 (닿기 피해 없음).
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class EnemyAttackRules
    {
        /// <summary>
        /// 지금 시각으로 상태를 진행한다. <paramref name="targetInRange"/>는 공격 범위 안에 살아 있는 대상이 있는가.
        /// 한 번에 시간이 많이 지나도(프레임 끊김) 치기는 한 번만 일어난다.
        /// </summary>
        public static AttackEvent Tick(ref EnemyAttackState s, double now, bool targetInRange, in EnemyAttackParams p)
        {
            if (s.Phase == AttackPhase.Windup)
            {
                if (now < s.PhaseEndsAt) return AttackEvent.None;
                s.Phase = AttackPhase.Recover;
                s.PhaseEndsAt += p.RecoverSeconds; // 실제로 친 시각 기준 (프레임 늦게 와도 쉬는 시간이 늘지 않게)
                return AttackEvent.Strike;
            }

            if (s.Phase == AttackPhase.Recover)
            {
                if (now < s.PhaseEndsAt) return AttackEvent.None;
                s.Phase = AttackPhase.Ready; // 쉬기가 끝나면 같은 갱신에서 바로 준비 상태로
            }

            if (!targetInRange) return AttackEvent.None;
            s.Phase = AttackPhase.Windup;
            s.PhaseEndsAt = now + p.WindupSeconds;
            return AttackEvent.WindupStarted;
        }

        /// <summary>몬스터와 플레이어(발 위치, XZ)가 공격 범위 안인가.</summary>
        public static bool InRange(float2 enemy, float2 player, float range) => math.distancesq(enemy, player) <= range * range;
    }
}
