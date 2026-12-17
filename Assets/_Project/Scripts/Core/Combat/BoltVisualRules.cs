using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 늦게 받은 탄은 판정 위치가 이미 총구에서 몇 m 앞이다. 그림만 보이는 총구에서 시작해 탄속으로 날린다.
    /// 판정 위치를 빨리 따라잡게 하면 초반만 빨라 보여서, 기본은 끝까지 같은 속도로 뒤따르고 끝난 자리에 늦게 닿는다.
    /// 판정에는 쓰지 않는다. 실행: 각자 로컬. 순수 C#.
    /// </summary>
    public static class BoltVisualRules
    {
        // 이보다 짧은 꼬리는 눈에 안 보인다 (m)
        private const float MinTailDistance = 0.05f;

        /// <summary>그림이 시작할 자리 = 보이는 총구. 실제 발사 위치와 너무 멀면(순간이동 직후 등) 실제 위치.</summary>
        public static float2 Start(float2 origin, float2 shownMuzzle, float maxGap) =>
            math.distancesq(origin, shownMuzzle) <= maxGap * maxGap ? shownMuzzle : origin;

        /// <summary>남은 어긋남 비율: 시작할 때 1, <paramref name="duration"/>초 뒤 0. 0초면 보정 없음.</summary>
        public static float Remaining(float elapsed, float duration) =>
            duration > 0f ? math.saturate(1f - elapsed / duration) : 0f;

        /// <summary>
        /// 지금 그림이 판정 위치에서 어긋날 만큼. 뒤처진 거리는 <paramref name="speedScale"/>배속으로만 줄이고(1이면 그대로 유지),
        /// 옆으로 어긋난 만큼은 <paramref name="sideSeconds"/>초 동안 없앤다 (속도가 거의 달라 보이지 않는다).
        /// </summary>
        public static float2 Offset(float2 startOffset, float2 direction, float speed, float speedScale, float elapsed, float sideSeconds)
        {
            float behind = math.max(0f, -math.dot(startOffset, direction));
            float2 side = startOffset + behind * direction;
            float left = math.max(0f, behind - speed * math.max(0f, speedScale - 1f) * elapsed);
            return side * Remaining(elapsed, sideSeconds) - left * direction;
        }

        /// <summary>
        /// 판정이 끝난 탄의 그림이 끝난 자리까지 날아갈 시간 (초). <paramref name="speed"/>에서 시작해 끝에 <paramref name="endScale"/>배가
        /// 되도록 고르게 빨라진다 → 표적이 먼저 반응하는 시간이 줄고, 빨라지는 곳은 명중 순간에 묻힌다. 그릴 만큼 멀지 않으면 0 (그리지 않는다).
        /// </summary>
        public static float TailSeconds(float2 from, float2 to, float speed, float endScale)
        {
            float distance = math.distance(from, to);
            if (!(distance >= MinTailDistance) || speed <= 0f) return 0f; // NaN도 0
            return distance / (speed * (1f + math.max(1f, endScale)) * 0.5f); // 평균 속도
        }

        /// <summary>시간이 <paramref name="time01"/>(0~1)만큼 지났을 때 날아간 거리 비율 (0~1).</summary>
        public static float TailProgress(float time01, float endScale)
        {
            float end = math.max(1f, endScale);
            return time01 * (2f + (end - 1f) * time01) / (1f + end);
        }
    }
}
