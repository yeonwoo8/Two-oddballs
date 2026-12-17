using Game.Player;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>발사 요청 판정 결과.</summary>
    public enum FireRejectReason : byte
    {
        None,
        NotOnPlanet,
        TooFast,        // 연사 간격보다 빠름
        OriginTooFar,   // 원점이 캐릭터에서 너무 멂
        BadDirection,   // 방향이 단위 벡터가 아님 (NaN 포함)
        TimeInFuture,   // 발사 시각이 서버 시각보다 앞섬
        TimeTooOld,     // 발사 시각이 너무 오래됨
        Overheated,     // 과열로 잠긴 동안 쏨 (정상 클라는 미리 막으므로 조작·버전 차이 신호)
    }

    /// <summary>발사 검증 허용치 (설정 SO에서 만든다).</summary>
    public readonly struct FireLimits
    {
        /// <summary>연사 간격 허용 오차 (초). 클라 시각 추정이 흔들려도 정상 연사가 거부되지 않게.</summary>
        public readonly float IntervalTolerance;
        /// <summary>총구 거리에 더해 허용하는 원점 오차 (m). 서버가 본 캐릭터 위치는 지연만큼 뒤처져 있다.</summary>
        public readonly float OriginSlack;
        /// <summary>받아 주는 가장 오래된 발사 (초 전).</summary>
        public readonly float MaxLagSeconds;
        /// <summary>서버 시각보다 앞선 발사 허용치 (초). 클라의 서버 시각 추정 오차.</summary>
        public readonly float MaxFutureSeconds;
        /// <summary>늦게 받은 탄을 앞당기는 최대 시간 (초).</summary>
        public readonly float MaxCatchUpSeconds;

        public FireLimits(float intervalTolerance, float originSlack, float maxLagSeconds, float maxFutureSeconds, float maxCatchUpSeconds)
        {
            IntervalTolerance = intervalTolerance;
            OriginSlack = originSlack;
            MaxLagSeconds = maxLagSeconds;
            MaxFutureSeconds = maxFutureSeconds;
            MaxCatchUpSeconds = maxCatchUpSeconds;
        }
    }

    /// <summary>발사 요청 하나 (클라가 보낸 값).</summary>
    public readonly struct FireRequest
    {
        public readonly float2 Origin;
        public readonly float2 Direction;
        /// <summary>쏜 순간의 서버 시각 (초, 쏜 쪽의 추정).</summary>
        public readonly double FireTime;

        public FireRequest(float2 origin, float2 direction, double fireTime)
        {
            Origin = origin;
            Direction = direction;
            FireTime = fireTime;
        }
    }

    /// <summary>
    /// 발사 이벤트 규칙: 서버 검증과, 늦게 받은 탄을 얼마나 앞당길지.
    /// 탄 시뮬레이션이 결정적이라 "N틱 늦게 만들어 N틱 앞당긴 탄"은 처음부터 쏜 탄과 같다.
    /// 실행: 검증은 서버, 앞당기기는 모두. 순수 C#.
    /// </summary>
    public static class FireRules
    {
        private const float DirectionLengthTolerance = 0.01f;
        // 시각 차를 틱으로 바꿀 때 부동소수 오차 여유 (0.1초 = 5.9999…틱이 5로 내려가지 않게)
        private const double TickEpsilon = 1e-6;

        /// <summary>
        /// 발사 요청을 검증한다. <paramref name="lastFireTime"/>은 이 플레이어가 마지막으로 승인받은 발사 시각
        /// (없으면 <see cref="double.NegativeInfinity"/>).
        /// </summary>
        public static FireRejectReason Validate(
            in FireRequest request, PlayerPlace place, float2 shooterPosition, double lastFireTime,
            float fireInterval, float muzzleDistance, double serverTime, in FireLimits limits)
        {
            if (place != PlayerPlace.OnPlanet) return FireRejectReason.NotOnPlanet;

            if (!math.all(math.isfinite(request.Direction))) return FireRejectReason.BadDirection;
            if (math.abs(math.length(request.Direction) - 1f) > DirectionLengthTolerance) return FireRejectReason.BadDirection;

            if (double.IsNaN(request.FireTime) || request.FireTime > serverTime + limits.MaxFutureSeconds)
                return FireRejectReason.TimeInFuture;
            if (request.FireTime < serverTime - limits.MaxLagSeconds) return FireRejectReason.TimeTooOld;

            if (request.FireTime - lastFireTime < fireInterval - limits.IntervalTolerance) return FireRejectReason.TooFast;

            if (!math.all(math.isfinite(request.Origin))) return FireRejectReason.OriginTooFar;
            float maxDistance = muzzleDistance + limits.OriginSlack;
            if (math.distancesq(request.Origin, shooterPosition) > maxDistance * maxDistance) return FireRejectReason.OriginTooFar;

            return FireRejectReason.None;
        }

        /// <summary>
        /// 발사 요청에 적을 시각. 클라의 서버 시각 추정은 패킷 손실 때 뒤로 튈 수 있어, 그대로 적으면 정상 연사가 TooFast가 된다.
        /// 그래서 직전 발사 + 연사 간격보다 이르지 않게 올린다. 단 그 값이 <paramref name="maxRewindSeconds"/>보다 크게 앞서면
        /// 직전 시각 쪽이 틀린 것으로 보고 버린다 (앞으로 튄 값이 계속 이어지지 않게). 실행: 소유자.
        /// </summary>
        public static double StampFireTime(double now, double lastFireTime, float fireInterval, float maxRewindSeconds)
        {
            double earliest = lastFireTime + fireInterval;
            return earliest > now && earliest - now <= maxRewindSeconds ? earliest : now;
        }

        /// <summary>쏜 뒤 지난 틱 수 (0 ~ 최대치). 미래 시각이면 0.</summary>
        public static int CatchUpTicks(double now, double fireTime, float maxCatchUpSeconds)
        {
            double elapsed = now - fireTime;
            if (!(elapsed > 0)) return 0; // NaN도 0
            int maxTicks = (int)(maxCatchUpSeconds * CombatTick.Rate);
            double ticks = math.floor(elapsed * CombatTick.Rate + TickEpsilon);
            return ticks >= maxTicks ? maxTicks : (int)ticks;
        }

        /// <summary>탄을 <paramref name="ticks"/>틱 진행한다 (중간에 죽으면 멈춤). 살아 있으면 true.</summary>
        public static bool Advance(ref BoltState bolt, in BoltParams p, ObstacleField field, int ticks) =>
            Advance(ref bolt, p, field, null, ticks, out _);

        /// <summary>
        /// 표적까지 보며 진행한다. 늦게 받은 탄을 앞당기는 사이 몬스터를 지나치면 그때 맞은 것으로 본다.
        /// </summary>
        /// <param name="hitTarget">앞당기는 중 맞은 표적 번호. 없으면 -1.</param>
        public static bool Advance(ref BoltState bolt, in BoltParams p, ObstacleField field, TargetField targets, int ticks, out int hitTarget)
        {
            hitTarget = -1;
            for (int i = 0; i < ticks && bolt.Alive; i++) BoltSimulation.Step(ref bolt, p, field, targets, out hitTarget);
            return bolt.Alive;
        }
    }
}
