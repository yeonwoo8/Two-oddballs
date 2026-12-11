using Unity.Mathematics;

namespace Game.Ship
{
    /// <summary>
    /// 엔진에 보석 넣기 규칙. 누르고 있는 동안 초당 일정 개수가 들어간다 — 프레임마다 더하지 않고
    /// "시작 시각부터 지금까지 들어갔어야 할 개수"로 계산해 프레임 속도와 무관하게 같은 결과를 낸다 (과열·광맥과 같은 방식).
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class EngineFeedRules
    {
        /// <summary>시작부터 지금까지 들어갔어야 할 총 개수. 누른 순간 1개가 바로 들어간다.</summary>
        public static int DueSince(double startTime, double now, float perSecond)
        {
            if (now < startTime || perSecond <= 0f) return now < startTime ? 0 : 1;
            return 1 + (int)math.floor((now - startTime) * perSecond);
        }

        /// <summary>이번에 실제로 넣을 개수: 원하는 만큼, 단 가진 개수와 게이지 빈자리를 넘지 않는다.</summary>
        public static int Accept(int want, int inInventory, int gauge, int required)
        {
            int room = required - gauge;
            int n = math.min(want, math.min(inInventory, room));
            return n > 0 ? n : 0;
        }

        /// <summary>이 행성 보석이 다 찼나.</summary>
        public static bool IsFull(int gauge, int required) => gauge >= required;

        /// <summary>다음 행성으로 출발할 수 있나: 지금 행성 게이지가 가득이고, 플레이어가 있고, 전원 우주선 안.</summary>
        public static bool CanLaunch(int gauge, int required, int playerCount, int playersOnPlanet) =>
            IsFull(gauge, required) && playerCount > 0 && playersOnPlanet == 0;
    }
}
