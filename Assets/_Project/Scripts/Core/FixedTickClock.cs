using System;

namespace Game.Core
{
    /// <summary>
    /// 고정 틱 시계. 가변 프레임 시간을 받아 "이번에 몇 틱을 진행할지"를 정하고,
    /// 틱 ↔ 초 변환을 제공한다. 시뮬레이션은 이 시계가 준 틱 단위로만 진행해야
    /// 프레임 속도와 무관하게 같은 결과가 나온다.
    /// 실행: 모두 (서버·클라이언트가 각자 같은 규칙으로 사용). 순수 C#.
    /// </summary>
    public sealed class FixedTickClock
    {
        // 0.1 + 0.2 같은 부동소수 누적 오차로 경계 틱을 놓치지 않기 위한 허용치 (틱 단위)
        private const double TickEpsilon = 1e-6;

        private double _accumulatedSeconds;

        /// <summary>초당 틱 수.</summary>
        public int TickRate { get; }

        /// <summary>한 틱의 길이(초). 시뮬레이션 스텝에 넘기는 고정 dt.</summary>
        public float TickDelta { get; }

        /// <summary>Advance 한 번에 진행할 수 있는 최대 틱 수. 넘는 시간은 버린다 (스파이럴 방지).</summary>
        public int MaxTicksPerAdvance { get; }

        /// <summary>지금까지 진행한 틱 수.</summary>
        public long CurrentTick { get; private set; }

        /// <summary>다음 틱까지 쌓인 시간의 비율(0~1). 렌더링 보간용.</summary>
        public float Alpha => (float)(_accumulatedSeconds * TickRate);

        public FixedTickClock(int tickRate, int maxTicksPerAdvance = 8)
        {
            if (tickRate <= 0) throw new ArgumentOutOfRangeException(nameof(tickRate));
            if (maxTicksPerAdvance <= 0) throw new ArgumentOutOfRangeException(nameof(maxTicksPerAdvance));

            TickRate = tickRate;
            TickDelta = 1f / tickRate;
            MaxTicksPerAdvance = maxTicksPerAdvance;
        }

        /// <summary>
        /// 경과 시간을 누적하고 이번에 진행할 틱 수를 돌려준다. CurrentTick도 그만큼 증가한다.
        /// </summary>
        public int Advance(double elapsedSeconds)
        {
            if (elapsedSeconds < 0) throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

            _accumulatedSeconds += elapsedSeconds;

            int ticks = (int)Math.Floor(_accumulatedSeconds * TickRate + TickEpsilon);
            if (ticks <= 0) return 0;

            if (ticks > MaxTicksPerAdvance)
            {
                // 너무 오래 멈췄다면(디버거, 로딩) 따라잡지 않고 남은 시간을 버린다.
                ticks = MaxTicksPerAdvance;
                _accumulatedSeconds = 0;
            }
            else
            {
                _accumulatedSeconds = Math.Max(0, _accumulatedSeconds - ticks / (double)TickRate);
            }

            CurrentTick += ticks;
            return ticks;
        }

        /// <summary>틱 번호를 시작 시점 기준 초로 바꾼다.</summary>
        public double TickToSeconds(long tick) => tick / (double)TickRate;

        /// <summary>초를 그 시점이 속한 틱 번호로 바꾼다 (내림).</summary>
        public long SecondsToTick(double seconds) => (long)Math.Floor(seconds * TickRate + TickEpsilon);
    }
}
