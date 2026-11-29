using Unity.Mathematics;

namespace Game.Player
{
    /// <summary>
    /// 우클릭 조준 카메라 규칙: 조준 중이면 조준 방향으로 시야를 밀고(look-ahead) 다가간다(줌 인).
    /// 값은 지수 감쇠로 부드럽게 따라간다 — 프레임 속도가 달라도 같은 시간이면 같은 위치.
    /// 실행: 각자 로컬 (카메라). 순수 C#.
    /// </summary>
    public static class AimCamera
    {
        /// <summary>목표 시야 이동량 (XZ, m). 조준 중이 아니거나 방향이 없으면 0.</summary>
        public static float2 TargetLookAhead(bool aiming, float2 aimDirection, float distance)
        {
            if (!aiming || math.lengthsq(aimDirection) < 1e-6f) return float2.zero;
            return math.normalize(aimDirection) * distance;
        }

        /// <summary>목표 카메라 거리 배율. 조준 중이면 줌 배율(1보다 작으면 줌 인), 아니면 1.</summary>
        public static float TargetZoom(bool aiming, float zoomScale) => aiming ? zoomScale : 1f;

        /// <summary>
        /// current를 target 쪽으로 지수 감쇠. sharpness가 클수록 빠르다.
        /// dt를 쪼개서 여러 번 불러도 한 번에 부른 것과 같다 (1 - e^(-k·dt)).
        /// </summary>
        public static float Damp(float current, float target, float sharpness, float dt) =>
            math.lerp(target, current, math.exp(-sharpness * dt));

        public static float2 Damp(float2 current, float2 target, float sharpness, float dt) =>
            math.lerp(target, current, math.exp(-sharpness * dt));
    }
}
