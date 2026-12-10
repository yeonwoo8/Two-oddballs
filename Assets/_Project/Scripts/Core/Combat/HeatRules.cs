using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 열 상태. 숫자 세 개뿐이고 "쏠 때만" 바뀐다 (매 프레임 깎지 않는다).
    /// </summary>
    public struct HeatState
    {
        /// <summary>마지막으로 쏜 직후의 열.</summary>
        public float HeatAfterLastShot;
        /// <summary>그 발사 시각 (서버 시각).</summary>
        public double LastShotTime;
        /// <summary>과열로 못 쏘는 끝 시각. 잠기지 않았으면 과거 시각(기본 0).</summary>
        public double LockedUntil;
    }

    /// <summary>열 수치 (WeaponData에서 만든다).</summary>
    public readonly struct HeatParams
    {
        public readonly float PerShot;
        public readonly float Max;
        /// <summary>잠긴 뒤 이 열까지 식으면 풀린다 (히스테리시스: 100에서 잠그고 60에서 푼다).</summary>
        public readonly float UnlockAt;
        /// <summary>마지막 발사 후 이 시간(초)이 지나야 식기 시작한다.</summary>
        public readonly float CoolDelay;
        public readonly float CoolPerSecond;

        public HeatParams(float perShot, float max, float unlockAt, float coolDelay, float coolPerSecond)
        {
            PerShot = perShot;
            Max = max;
            UnlockAt = unlockAt;
            CoolDelay = coolDelay;
            CoolPerSecond = coolPerSecond;
        }
    }

    /// <summary>
    /// 과열 규칙. 열을 매 프레임 깎지 않고 "마지막 발사 후 얼마나 지났나"로 그때그때 계산한다 → Update가 필요 없고,
    /// 소유자(예측)와 서버(판정)가 같은 발사 시각을 넣으면 같은 답이 나온다 (열은 네트워크로 보내지 않는다).
    ///   - 마지막 발사 후 CoolDelay 동안은 그대로, 그 뒤 초당 CoolPerSecond씩 식는다
    ///   - Max에 닿으면 잠긴다. 잠긴 동안은 쏠 수 없어 열이 오르지 않으므로, UnlockAt까지 식는 시각을 잠그는 순간 미리 계산한다
    /// 실행: 모두 (소유자 예측, 서버 검증, UI). 순수 C#.
    /// </summary>
    public static class HeatRules
    {
        // 부동소수 오차 여유: 풀린 직후 열이 59.999…로 계산돼도 4발째(99.999…)에 잠기게
        private const float LockEpsilon = 0.01f;

        /// <summary>지금 열 (0~Max).</summary>
        public static float HeatAt(in HeatState s, double now, in HeatParams p)
        {
            double cooling = math.max(0.0, now - s.LastShotTime - p.CoolDelay);
            return (float)math.max(0.0, s.HeatAfterLastShot - cooling * p.CoolPerSecond);
        }

        /// <summary>쏠 수 있나 (잠금이 끝났나).</summary>
        public static bool CanFire(in HeatState s, double now) => now >= s.LockedUntil;

        /// <summary>잠겨 있나 (UI용).</summary>
        public static bool IsLocked(in HeatState s, double now) => now < s.LockedUntil;

        /// <summary>한 발 쏨: 열 +PerShot. Max에 닿으면 잠그고, UnlockAt까지 식는 시각을 풀리는 시각으로 둔다.</summary>
        public static void OnFire(ref HeatState s, double now, in HeatParams p)
        {
            float heat = HeatAt(s, now, p) + p.PerShot;
            s.HeatAfterLastShot = math.min(heat, p.Max);
            s.LastShotTime = now;
            if (heat >= p.Max - LockEpsilon)
                s.LockedUntil = now + p.CoolDelay + (double)(p.Max - p.UnlockAt) / p.CoolPerSecond;
        }

        /// <summary>처음 상태로 (사망·부활 등). 소유자와 서버가 함께 불러야 어긋나지 않는다.</summary>
        public static void Reset(ref HeatState s) => s = default;
    }
}
