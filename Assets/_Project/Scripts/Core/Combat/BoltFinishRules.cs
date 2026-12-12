using Game.Core;
using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 서버가 "이 탄은 여기서 맞았다"고 알려 온 탄을 내 화면에서 언제 끝낼지.
    /// 지연 보정 때문에 서버 탄이 늘 조금 앞서 있어, 알림은 보통 내 탄이 닿기 직전에 온다 → 남은 거리만큼 마저 날린다.
    /// 실행: 클라이언트. 순수 C#.
    /// </summary>
    public static class BoltFinishRules
    {
        private const float TickEpsilon = 1e-3f;

        /// <summary>맞은 자리까지 남은 틱. 이미 지나쳤거나 그 자리면 0 (바로 끝낸다).</summary>
        public static int TicksLeft(float2 position, float2 direction, float2 hitPoint, float speed)
        {
            float left = math.dot(hitPoint - position, direction);
            if (!(left > 0f) || speed <= 0f) return 0; // NaN도 0
            return (int)math.ceil(left / (speed * CombatTick.Delta) - TickEpsilon);
        }
    }
}
