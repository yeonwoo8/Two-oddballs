using Unity.Mathematics;

namespace Game.UI
{
    /// <summary>
    /// 행성 보석 게이지 규칙: 엔진에 넣은 만큼(채움) + 내가 들고 있어 돌아가면 더해질 만큼(예정).
    /// 실행: 각자 로컬 (HUD). 순수 C#.
    /// </summary>
    public static class GemGaugeRules
    {
        /// <summary>엔진에 넣은 비율 (0~1).</summary>
        public static float Filled(int gauge, int required) => required > 0 ? math.saturate((float)gauge / required) : 0f;

        /// <summary>예정 구간이 끝나는 비율 (넣은 것 + 들고 있는 것, 1을 넘지 않음).</summary>
        public static float WithCarried(int gauge, int carried, int required) => Filled(gauge + math.max(0, carried), required);

        /// <summary>보여 줄 퍼센트. 내림이라 정말 다 찼을 때만 100.</summary>
        public static int Percent(int gauge, int required) =>
            required > 0 ? math.clamp((int)((long)gauge * 100 / required), 0, 100) : 0;
    }
}
