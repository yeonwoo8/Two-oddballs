using System;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>탄 시뮬레이션 공용 상수.</summary>
    public static class CombatTick
    {
        /// <summary>탄 시뮬레이션 초당 틱. 서버·클라가 같은 값을 써야 같은 궤적이 나온다.</summary>
        public const int Rate = 60;

        /// <summary>한 틱의 길이(초).</summary>
        public const float Delta = 1f / Rate;
    }

    /// <summary>탄 한 종류의 수치 (무기 데이터에서 만든다).</summary>
    public readonly struct BoltParams
    {
        public readonly float Speed;
        public readonly int MaxBounces;
        public readonly int LifetimeTicks;
        public readonly float Radius;

        public BoltParams(float speed, int maxBounces, int lifetimeTicks, float radius)
        {
            Speed = speed;
            MaxBounces = maxBounces;
            LifetimeTicks = lifetimeTicks;
            Radius = radius;
        }
    }

    /// <summary>탄 하나의 상태. struct라 배열에 담아 할당 없이 돌린다.</summary>
    public struct BoltState
    {
        public float2 Position;
        /// <summary>직전 틱 위치 (렌더링 보간용).</summary>
        public float2 PreviousPosition;
        /// <summary>단위 방향.</summary>
        public float2 Direction;
        public int BouncesLeft;
        public int AgeTicks;
        public bool Alive;

        public static BoltState Spawn(float2 position, float2 direction, in BoltParams p)
        {
            return new BoltState
            {
                Position = position,
                PreviousPosition = position,
                Direction = math.normalizesafe(direction),
                BouncesLeft = p.MaxBounces,
                AgeTicks = 0,
                Alive = true,
            };
        }
    }

    /// <summary>한 틱에 일어난 일 (연출·사운드용).</summary>
    [Flags]
    public enum BoltStepEvents : byte
    {
        None = 0,
        Bounced = 1,
        HitObstacle = 2, // 튕길 횟수를 다 써서 벽에 맞고 사라짐
        Expired = 4,     // 수명 끝
        HitTarget = 8,   // 표적(몬스터)에 맞고 사라짐
    }

    /// <summary>
    /// 에너지탄 시뮬레이션 (XZ 평면 2D). 고정 틱 단위로만 진행하고 프레임 시간을 쓰지 않는다.
    /// 같은 시작 상태·장애물·틱 수면 언제 어디서 돌려도 같은 궤적.
    /// 실행: 모두 (서버는 정답, 클라는 표시·예측). 순수 C#, 할당 없음.
    /// </summary>
    public static class BoltSimulation
    {
        // 한 틱에 튕김을 몇 번까지 처리할지 (모서리 끼임 무한 반복 방지)
        private const int MaxSweepsPerTick = 4;
        // 반사 후 벽에서 띄우는 거리 (다음 스윕이 같은 면에서 바로 다시 맞지 않게)
        private const float Skin = 1e-3f;

        /// <summary>한 틱 진행 (표적 없음). 죽은 탄은 아무것도 하지 않는다.</summary>
        public static BoltStepEvents Step(ref BoltState bolt, in BoltParams p, ObstacleField field) =>
            Step(ref bolt, p, field, null, out _);

        /// <summary>
        /// 한 틱 진행. 장애물과 표적 중 먼저 닿는 쪽이 이긴다: 장애물이면 튕기고, 표적이면 그 자리에서 사라진다
        /// (몬스터에는 튕기지 않는다). 튕긴 뒤 같은 틱 안에서 표적에 맞을 수도 있다.
        /// </summary>
        /// <param name="hitTarget">맞은 표적 번호 (<see cref="TargetField"/> 추가 순서). 없으면 -1.</param>
        public static BoltStepEvents Step(ref BoltState bolt, in BoltParams p, ObstacleField field, TargetField targets, out int hitTarget)
        {
            hitTarget = -1;
            if (!bolt.Alive) return BoltStepEvents.None;

            BoltStepEvents events = BoltStepEvents.None;
            bolt.PreviousPosition = bolt.Position;
            float remaining = p.Speed * CombatTick.Delta;

            for (int i = 0; i < MaxSweepsPerTick && remaining > 0f; i++)
            {
                float2 target = bolt.Position + bolt.Direction * remaining;
                bool hitWall = field.Sweep(bolt.Position, target, p.Radius, out float t, out float2 normal);

                // 표적이 벽보다 가깝거나 같으면 표적 명중
                if (targets != null && targets.Sweep(bolt.Position, target, p.Radius, out float targetT, out int index)
                    && (!hitWall || targetT <= t))
                {
                    bolt.Position += bolt.Direction * (remaining * targetT);
                    bolt.Alive = false;
                    hitTarget = index;
                    return events | BoltStepEvents.HitTarget;
                }

                if (!hitWall)
                {
                    bolt.Position = target;
                    remaining = 0f;
                    break;
                }

                bolt.Position += bolt.Direction * (remaining * t);

                // 장애물 안에서 시작했거나 튕길 횟수를 다 씀 → 여기서 끝
                if (math.all(normal == float2.zero) || bolt.BouncesLeft <= 0)
                {
                    bolt.Alive = false;
                    return events | BoltStepEvents.HitObstacle;
                }

                bolt.Direction = math.reflect(bolt.Direction, normal);
                bolt.Position += normal * Skin;
                bolt.BouncesLeft--;
                remaining *= 1f - t;
                events |= BoltStepEvents.Bounced;
            }

            bolt.AgeTicks++;
            if (bolt.AgeTicks >= p.LifetimeTicks)
            {
                bolt.Alive = false;
                events |= BoltStepEvents.Expired;
            }

            return events;
        }
    }
}
