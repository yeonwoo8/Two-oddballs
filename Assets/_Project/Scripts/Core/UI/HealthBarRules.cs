using Unity.Mathematics;

namespace Game.UI
{
    /// <summary>
    /// 머리 위 체력 바 규칙: 채움 비율과 화면에 띄울지.
    /// 실행: 각자 로컬 (HUD). 순수 C#.
    /// </summary>
    public static class HealthBarRules
    {
        /// <summary>채움 비율 0~1. 최대가 0 이하면 0.</summary>
        public static float Fill(int current, int max) => max > 0 ? math.saturate((float)current / max) : 0f;

        /// <summary>
        /// 띄울지: 살아 있고, 카메라 앞이고, 화면(여백 포함) 안일 때. 화면 밖 몬스터의 바가 가장자리에 붙어 보이지 않게.
        /// </summary>
        public static bool ShouldShow(int current, float3 screenPoint, float2 screenSize, float margin)
        {
            if (current <= 0 || screenPoint.z <= 0f) return false;
            return screenPoint.x >= -margin && screenPoint.x <= screenSize.x + margin
                && screenPoint.y >= -margin && screenPoint.y <= screenSize.y + margin;
        }
    }
}
