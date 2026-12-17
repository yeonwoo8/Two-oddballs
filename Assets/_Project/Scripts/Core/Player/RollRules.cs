using Unity.Mathematics;

namespace Game.Player
{
    /// <summary>구르기 수치 (RollSettings에서 만든다).</summary>
    public readonly struct RollParams
    {
        /// <summary>한 번에 가는 거리 (m).</summary>
        public readonly float Distance;
        /// <summary>구르는 시간 (초). 이 동안 이동·회전을 구르기가 맡고 사격·조준이 막힌다.</summary>
        public readonly float Duration;
        /// <summary>시작부터 무적인 시간 (초). Duration보다 짧다: 끝부분은 맞을 수 있다.</summary>
        public readonly float InvulnerableSeconds;
        /// <summary>구르기가 끝난 뒤 다시 구를 수 있을 때까지 (초).</summary>
        public readonly float Cooldown;
        /// <summary>끝 속도 / 시작 속도 (0~1). 1이면 같은 속도, 작을수록 처음에 확 나가고 끝에 감속.</summary>
        public readonly float EndSpeedRatio;

        public RollParams(float distance, float duration, float invulnerableSeconds, float cooldown, float endSpeedRatio)
        {
            Distance = distance;
            Duration = duration;
            InvulnerableSeconds = invulnerableSeconds;
            Cooldown = cooldown;
            EndSpeedRatio = endSpeedRatio;
        }

        /// <summary>시작과 다음 시작 사이 최소 간격 (구르는 시간 + 쿨타임).</summary>
        public float MinInterval => Duration + Cooldown;
    }

    /// <summary>서버가 구르기 시작을 받아 주지 않은 이유.</summary>
    public enum RollRejectReason : byte
    {
        None,
        /// <summary>직전 구르기 + 쿨타임보다 이르다.</summary>
        TooSoon,
        /// <summary>시작 시각이 너무 옛날 (지연이 아주 크거나 조작).</summary>
        TooOld,
        /// <summary>죽어 있다.</summary>
        Dead,
    }

    /// <summary>
    /// 구르기 규칙. 상태는 "언제 시작했나" 하나뿐이고, 진행·무적·쿨타임은 그 시각과 지금 시각으로 그때그때 계산한다
    /// (매 프레임 깎는 타이머 없음 → 소유자와 서버가 같은 시작 시각을 넣으면 같은 답).
    ///   - 이동: 속도가 시작에서 끝으로 일정하게 줄어든다(선형). 프레임마다 "지금까지 간 거리"의 차이만큼 움직여 프레임 속도와 무관하게 정확히 Distance를 간다
    ///   - 방향: 이동 입력이 있으면 그쪽, 없으면 조준(커서) 쪽, 그것도 없으면 지금 바라보는 쪽
    /// 실행: 모두 (소유자 이동·쿨타임 예측, 서버 무적·쿨타임 검증). 순수 C#.
    /// </summary>
    public static class RollRules
    {
        /// <summary>시작 시각 비교 여유 (부동소수 오차).</summary>
        private const double Epsilon = 1e-6;

        /// <summary>아직 구른 적 없음을 나타내는 시작 시각.</summary>
        public const double Never = double.NegativeInfinity;

        /// <summary>지금 새로 구를 수 있나 (직전 시작 + 구르는 시간 + 쿨타임이 지났나).</summary>
        public static bool CanStart(double lastStart, double now, in RollParams p) => now - lastStart >= p.MinInterval - Epsilon;

        /// <summary>구르는 중인가 [시작, 시작 + Duration).</summary>
        public static bool IsRolling(double start, double now, in RollParams p) => now >= start && now < start + p.Duration;

        /// <summary>무적인가 [시작, 시작 + InvulnerableSeconds).</summary>
        public static bool IsInvulnerable(double start, double now, in RollParams p) =>
            now >= start && now < start + math.min(p.InvulnerableSeconds, p.Duration);

        /// <summary>시작 후 elapsed초까지 간 거리 (0 ~ Distance). 범위 밖은 0 또는 Distance로 자른다.</summary>
        public static float DistanceAt(float elapsed, in RollParams p)
        {
            if (p.Duration <= 0f) return p.Distance;
            float t = math.clamp(elapsed, 0f, p.Duration);
            float ratio = math.clamp(p.EndSpeedRatio, 0f, 1f);
            // v(t) = v0 - (v0 - v1)·t/T, 넓이 = (v0 + v1)/2·T = Distance, v1 = ratio·v0
            float v0 = 2f * p.Distance / (p.Duration * (1f + ratio));
            float v1 = ratio * v0;
            return v0 * t - (v0 - v1) * t * t / (2f * p.Duration);
        }

        /// <summary>from초에서 to초 사이 이동 거리 (프레임 이동량).</summary>
        public static float DistanceBetween(float from, float to, in RollParams p) => DistanceAt(to, p) - DistanceAt(from, p);

        /// <summary>
        /// 구를 방향 (XZ, 길이 1). 이동 입력 → 조준 → 지금 바라보는 방향 순. 모두 없으면 (0, 1).
        /// </summary>
        public static float2 PickDirection(float2 move, bool hasAim, float2 aim, float2 forward)
        {
            if (math.lengthsq(move) > 1e-4f) return math.normalize(move);
            if (hasAim && math.lengthsq(aim) > 1e-6f) return math.normalize(aim);
            if (math.lengthsq(forward) > 1e-6f) return math.normalize(forward);
            return new float2(0f, 1f);
        }

        /// <summary>
        /// 보낼 시작 시각. 손실 중엔 클라의 서버 시각이 뒤로 튀어 "직전 시작 + 간격"보다 이르게 찍힐 수 있다
        /// (실제로는 간격이 지났는데 서버가 TooSoon으로 거절 → 무적을 잃음). 그럴 땐 그 최소 시각으로 올린다.
        /// 단 maxRewind보다 크게 앞서면 직전 시각 쪽이 틀린 것으로 보고 지금 시각을 쓴다. 실행: 소유자.
        /// </summary>
        public static double StampStartTime(double now, double lastStart, in RollParams p, float maxRewind)
        {
            double earliest = lastStart + p.MinInterval;
            return earliest > now && earliest - now <= maxRewind ? earliest : now;
        }

        /// <summary>
        /// 게스트가 받을 피해를 서버가 미뤄 둘 시간 (초). 게스트는 늦은 시계로 예고를 보고, 구르기 알림은 다시 편도만큼 늦게 온다
        /// (측정: 늦음 ≈ 0.06초 + 왕복). 그만큼 기다렸다 판정해야 게스트 화면에서 피한 구르기가 통한다.
        /// 호스트 자신은 지연이 없어 0. maxSeconds로 묶어 조작으로 무적을 늘릴 수 있는 폭을 제한한다.
        /// </summary>
        public static float DamageDelay(bool ownerIsHost, float rttSeconds, float baseSeconds, float maxSeconds)
        {
            if (ownerIsHost) return 0f;
            if (!(rttSeconds >= 0f)) rttSeconds = 0f; // 아직 못 잼(NaN·음수)
            return math.clamp(baseSeconds + rttSeconds, 0f, maxSeconds);
        }

        /// <summary>
        /// 서버 검증. 받아 주면 <paramref name="acceptedStart"/>에 무적 계산에 쓸 시작 시각을 넣는다
        /// (미래 시각이면 지금으로 당긴다: 클라 시계가 앞서도 무적이 늘어나지 않게).
        /// </summary>
        /// <param name="tolerance">간격 오차 허용 (클라의 서버 시각 추정 흔들림).</param>
        /// <param name="maxAge">받아 주는 가장 오래된 시작 (초).</param>
        public static RollRejectReason Validate(double requestedStart, double lastAcceptedStart, double now, bool isDead,
            in RollParams p, float tolerance, float maxAge, out double acceptedStart)
        {
            acceptedStart = math.min(requestedStart, now);
            if (isDead) return RollRejectReason.Dead;
            if (double.IsNaN(requestedStart) || now - requestedStart > maxAge) return RollRejectReason.TooOld;
            if (acceptedStart - lastAcceptedStart < p.MinInterval - tolerance - Epsilon) return RollRejectReason.TooSoon;
            return RollRejectReason.None;
        }
    }
}
