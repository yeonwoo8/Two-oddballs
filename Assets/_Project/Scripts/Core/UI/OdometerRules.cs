using Unity.Mathematics;

namespace Game.UI
{
    /// <summary>
    /// 아날로그 숫자판(주행 거리계) 규칙. 일의 자리는 계속 구르고, 윗자리는 아랫자리가 9 → 0으로 넘어갈 때만 같이 구른다.
    /// 실행: 각자 로컬 (HUD). 순수 C#, 할당 없음.
    /// </summary>
    public static class OdometerRules
    {
        /// <summary>한 자리 바퀴의 위치 (0 이상 10 미만). 3.5 = 3과 4 사이.</summary>
        /// <param name="digit">0 = 일의 자리, 1 = 십의 자리 …</param>
        public static float Wheel(float shown, int digit)
        {
            int place = 1;
            for (int i = 0; i < digit; i++) place *= 10;
            int whole = (int)math.floor(shown / place);
            float lower = shown - (float)whole * place; // 이 자리 아래 값 (0 ~ place)
            float roll = math.saturate(lower - (place - 1));
            return (whole % 10 + roll) % 10f;
        }

        /// <summary>보이는 값을 목표로 굴린다. 차이가 클수록 빠르고, 다 오면 정확히 목표.</summary>
        /// <param name="catchUpPerSecond">1초에 남은 차이의 몇 배를 좇나.</param>
        /// <param name="minPerSecond">가장 느릴 때의 초당 변화.</param>
        public static float Step(float shown, int target, float catchUpPerSecond, float minPerSecond, float deltaTime)
        {
            float gap = target - shown;
            float move = math.max(math.abs(gap) * catchUpPerSecond, minPerSecond) * deltaTime;
            return math.abs(gap) <= move ? target : shown + math.sign(gap) * move;
        }

        /// <summary>자릿수로 보일 수 있는 최대값으로 자른다 (넘치면 9999처럼 가득).</summary>
        public static int Clamp(int value, int digits)
        {
            int limit = 1;
            for (int i = 0; i < digits; i++) limit *= 10;
            return math.clamp(value, 0, limit - 1);
        }
    }
}
