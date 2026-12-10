using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 밸런스 창에 보여 줄 파생 수치 계산. 과열은 게임과 같은 <see cref="HeatRules"/>로 한 발씩 돌려 본다
    /// (식을 따로 만들면 게임 규칙이 바뀔 때 창의 숫자만 틀리게 된다).
    /// 가정: 버튼을 계속 누르고 모두 명중, 탄 비행 시간은 빼고, 프레임 지연 없음.
    /// 실행: 에디터 도구와 테스트. 순수 C#.
    /// </summary>
    public static class BalanceMath
    {
        // 발사 시각을 더해 가며 생기는 부동소수 오차 여유
        private const double TimeEpsilon = 1e-6;

        /// <summary>죽이는 데 필요한 타수. 피해가 0이면 못 죽이므로 0.</summary>
        public static int HitsToKill(int health, int damage) =>
            damage <= 0 ? 0 : (health + damage - 1) / damage;

        /// <summary>첫 발부터 <paramref name="shots"/>번째 발까지 걸리는 시간 (초). 과열로 잠기면 풀릴 때까지 기다린다.</summary>
        public static double SecondsToFire(int shots, float fireInterval, in HeatParams heat)
        {
            var state = new HeatState();
            double time = 0;
            double lastShot = 0;
            for (int i = 0; i < shots; i++)
            {
                time = math.max(time, state.LockedUntil);
                HeatRules.OnFire(ref state, time, heat);
                lastShot = time;
                time += fireInterval;
            }
            return lastShot;
        }

        /// <summary>
        /// 식은 상태에서 계속 쏠 때 처음 과열되는 발수. <paramref name="maxShots"/> 안에 안 잠기면 0.
        /// </summary>
        public static int ShotsToOverheat(float fireInterval, in HeatParams heat, out double seconds, int maxShots = 1000)
        {
            var state = new HeatState();
            for (int i = 0; i < maxShots; i++)
            {
                double time = i * (double)fireInterval;
                HeatRules.OnFire(ref state, time, heat);
                if (!HeatRules.IsLocked(state, time)) continue;
                seconds = time;
                return i + 1;
            }
            seconds = 0;
            return 0;
        }

        /// <summary><paramref name="windowSeconds"/> 동안 계속 쏠 때의 초당 피해 (과열 휴식 포함).</summary>
        public static double SustainedDps(int damage, float fireInterval, in HeatParams heat, double windowSeconds = 60)
        {
            if (fireInterval <= 0 || windowSeconds <= 0) return 0;

            var state = new HeatState();
            int shots = 0;
            for (double time = 0; time < windowSeconds - TimeEpsilon; time += fireInterval)
            {
                time = math.max(time, state.LockedUntil);
                if (time >= windowSeconds - TimeEpsilon) break;
                HeatRules.OnFire(ref state, time, heat);
                shots++;
            }
            return shots * damage / windowSeconds;
        }

        /// <summary>
        /// 붙어 있는 몬스터가 <paramref name="hits"/>번 칠 때까지 걸리는 시간 (초).
        /// 매번 예고 후 치고, 다음 공격은 쉰 뒤 다시 예고한다 (<see cref="EnemyAttackRules"/>).
        /// </summary>
        public static double SecondsToStrike(int hits, in EnemyAttackParams attack) =>
            hits <= 0 ? 0 : attack.WindupSeconds + (hits - 1) * (double)(attack.WindupSeconds + attack.RecoverSeconds);
    }
}
