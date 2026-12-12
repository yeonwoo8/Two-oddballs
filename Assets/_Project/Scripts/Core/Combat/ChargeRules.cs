using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>돌진 단계.</summary>
    public enum ChargePhase : byte
    {
        /// <summary>돌진하지 않음 (걷기·근접 공격). 쿨타임이 지나고 조건이 맞으면 준비 시작.</summary>
        Ready = 0,
        /// <summary>준비 중: 제자리, 방향 고정. 등에서 반응이 터지면 끊긴다.</summary>
        Windup = 1,
        Charging = 2,
        /// <summary>기절: 끊겼거나 광맥·장애물에 박음.</summary>
        Stunned = 3,
    }

    /// <summary>이번 갱신에서 일어난 일.</summary>
    public enum ChargeEvent : byte
    {
        None = 0,
        ChargeStarted = 1,
        /// <summary>기절이 풀림.</summary>
        Recovered = 2,
    }

    /// <summary>돌진 수치 (<c>EnemyChargeData</c>에서 만든다).</summary>
    public readonly struct ChargeParams
    {
        public readonly float WindupSeconds;
        public readonly float Speed;
        public readonly float MaxDistance;
        /// <summary>대상이 이 거리 사이일 때만 준비를 시작한다.</summary>
        public readonly float MinRange;
        public readonly float MaxRange;
        /// <summary>갈 수 있는 길이가 이보다 짧으면 시작하지 않는다 (벽에 코를 박고 돌진하지 않게).</summary>
        public readonly float MinPath;
        public readonly float StunSeconds;
        public readonly float CooldownSeconds;

        public ChargeParams(float windupSeconds, float speed, float maxDistance, float minRange, float maxRange, float minPath,
            float stunSeconds, float cooldownSeconds)
        {
            WindupSeconds = windupSeconds;
            Speed = speed;
            MaxDistance = maxDistance;
            MinRange = minRange;
            MaxRange = maxRange;
            MinPath = minPath;
            StunSeconds = stunSeconds;
            CooldownSeconds = cooldownSeconds;
        }
    }

    /// <summary>돌진 경로: 시작할 때 정해지고 바뀌지 않는다.</summary>
    public readonly struct ChargePath
    {
        public readonly float2 Origin;
        public readonly float2 Direction;
        public readonly float Length;
        /// <summary>끝이 장애물인가 (박고 기절). 아니면 힘이 다하거나 행성 가장자리라 그냥 멈춘다.</summary>
        public readonly bool EndsAtWall;

        public ChargePath(float2 origin, float2 direction, float length, bool endsAtWall)
        {
            Origin = origin;
            Direction = direction;
            Length = length;
            EndsAtWall = endsAtWall;
        }

        public float2 PointAt(float distance) => Origin + Direction * distance;
    }

    /// <summary>몬스터 한 마리의 돌진 상태. 시각만 담는다 (프레임 수와 무관).</summary>
    public struct ChargeState
    {
        public ChargePhase Phase;
        /// <summary>준비·기절이 끝나는 서버 시각.</summary>
        public double PhaseEndsAt;
        public double ChargeStartedAt;
        /// <summary>다음 준비를 시작할 수 있는 서버 시각.</summary>
        public double ReadyAt;
        public ChargePath Path;
    }

    /// <summary>
    /// 등껍질 돌진: 준비(방향 고정) → 곧게 돌진 → 광맥·장애물에 박으면 기절, 아니면 멈춤 → 쿨타임.
    /// 이동한 거리는 시각으로 계산하므로 프레임 속도와 무관하고, 준비 때 정한 경로를 그대로 화면에 예고할 수 있다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class ChargeRules
    {
        /// <summary>
        /// 이 방향으로 어디까지 갈 수 있나: 최대 거리, 장애물, 행성 가장자리 중 가장 가까운 것.
        /// 광맥은 돌진하는 사이 다 캐지거나 다시 생길 수 있어 여기서 보지 않고 돌진 중에 확인한다.
        /// </summary>
        public static ChargePath PlanPath(float2 origin, float2 direction, float bodyRadius, ObstacleField field, float walkRadius, in ChargeParams p)
        {
            float length = math.min(p.MaxDistance, DistanceToEdge(origin, direction, walkRadius - bodyRadius));
            bool wall = field.Sweep(origin, origin + direction * length, bodyRadius, out float t, out _);
            return new ChargePath(origin, direction, wall ? length * t : length, wall);
        }

        public static bool CanStart(in ChargeState s, double now, float targetDistance, float pathLength, in ChargeParams p) =>
            s.Phase == ChargePhase.Ready && now >= s.ReadyAt
            && targetDistance >= p.MinRange && targetDistance <= p.MaxRange
            && pathLength >= p.MinPath;

        /// <summary>준비 시작: 방향과 경로가 여기서 굳는다.</summary>
        public static void StartWindup(ref ChargeState s, double now, in ChargePath path, in ChargeParams p)
        {
            s.Phase = ChargePhase.Windup;
            s.PhaseEndsAt = now + p.WindupSeconds;
            s.Path = path;
        }

        /// <summary>준비 → 돌진, 기절 → 준비 가능. 시각이 많이 지나도 한 번에 한 단계만.</summary>
        public static ChargeEvent Tick(ref ChargeState s, double now, in ChargeParams p)
        {
            if (now < s.PhaseEndsAt) return ChargeEvent.None;
            switch (s.Phase)
            {
                case ChargePhase.Windup:
                    s.Phase = ChargePhase.Charging;
                    s.ChargeStartedAt = s.PhaseEndsAt; // 프레임이 늦게 와도 예고한 시각에 출발한 것으로
                    return ChargeEvent.ChargeStarted;
                case ChargePhase.Stunned:
                    s.Phase = ChargePhase.Ready;
                    s.ReadyAt = s.PhaseEndsAt + p.CooldownSeconds;
                    return ChargeEvent.Recovered;
                default:
                    return ChargeEvent.None;
            }
        }

        /// <summary>돌진 시작부터 지금까지 간 거리 (경로 길이를 넘지 않음).</summary>
        public static float TravelAt(in ChargeState s, double now, in ChargeParams p) =>
            math.clamp((float)(now - s.ChargeStartedAt) * p.Speed, 0f, s.Path.Length);

        /// <summary>등에서 반응이 터짐: 준비 중일 때만 끊고 기절시킨다.</summary>
        public static bool TryInterrupt(ref ChargeState s, double now, bool fromBack, in ChargeParams p)
        {
            if (s.Phase != ChargePhase.Windup || !fromBack) return false;
            Stun(ref s, now, p);
            return true;
        }

        /// <summary>돌진 끝. 박았으면 기절, 아니면 바로 쿨타임.</summary>
        public static void EndCharge(ref ChargeState s, double now, bool crashed, in ChargeParams p)
        {
            if (crashed)
            {
                Stun(ref s, now, p);
                return;
            }
            s.Phase = ChargePhase.Ready;
            s.ReadyAt = now + p.CooldownSeconds;
        }

        private static void Stun(ref ChargeState s, double now, in ChargeParams p)
        {
            s.Phase = ChargePhase.Stunned;
            s.PhaseEndsAt = now + p.StunSeconds;
        }

        /// <summary>
        /// from → to로 움직이는 원이 가만히 있는 원에 닿는가 (반지름은 합쳐서). t는 닿는 순간 0~1.
        /// 이미 겹쳐 있으면 그쪽으로 다가갈 때만 닿은 것으로 본다 (등 뒤의 광맥을 부수지 않게).
        /// </summary>
        public static bool SweepCircle(float2 from, float2 to, float2 center, float radius, out float t)
        {
            t = 0f;
            float2 delta = to - from;
            float2 toCenter = center - from;
            float approach = math.dot(delta, toCenter);
            if (approach <= 0f) return false;

            float c = math.lengthsq(toCenter) - radius * radius;
            if (c <= 0f) return true;
            float a = math.lengthsq(delta);
            float discriminant = approach * approach - a * c;
            if (discriminant < 0f) return false;
            t = (approach - math.sqrt(discriminant)) / a;
            return t <= 1f;
        }

        // 원(행성) 안에서 그 방향으로 가장자리까지
        private static float DistanceToEdge(float2 origin, float2 direction, float radius)
        {
            float b = math.dot(origin, direction);
            float discriminant = b * b - (math.lengthsq(origin) - radius * radius);
            return discriminant <= 0f ? 0f : math.max(0f, -b + math.sqrt(discriminant));
        }
    }
}
