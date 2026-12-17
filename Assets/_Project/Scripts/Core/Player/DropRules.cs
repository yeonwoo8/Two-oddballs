using Unity.Mathematics;

namespace Game.Player
{
    /// <summary>
    /// 가방에서 바닥에 떨어뜨리는 규칙. 실행: 서버 (소유자는 헛된 요청을 줄이는 데만 쓴다). 순수 C#.
    /// </summary>
    public static class DropRules
    {
        /// <summary>떨어뜨릴 수 있는 상태인가: 행성 위에 살아 있을 때만 (우주선 안에서는 바닥 뭉치가 바로 정리된다).</summary>
        public static bool CanDrop(PlayerPlace place, bool isDead) => place == PlayerPlace.OnPlanet && !isDead;

        /// <summary>이번에 떨어뜨릴 개수: 정해진 묶음만큼, 모자라면 있는 만큼.</summary>
        public static int Amount(int held, int perDrop) => math.max(0, math.min(held, perDrop));
    }

    /// <summary>
    /// 누르고 있으면 되풀이되는 버튼: 누르는 순간 한 번, 조금 뒤부터 빠르게. 실행: 각자 로컬. 순수 C#.
    /// </summary>
    public struct HoldRepeat
    {
        private bool _wasHeld;
        private float _untilNext;

        /// <summary>한 프레임 진행. 반환: 이번 프레임에 한 번 누른 것으로 칠까.</summary>
        public bool Step(bool held, float deltaTime, float firstDelay, float interval)
        {
            if (!held)
            {
                _wasHeld = false;
                return false;
            }
            if (!_wasHeld)
            {
                _wasHeld = true;
                _untilNext = firstDelay;
                return true;
            }
            _untilNext -= deltaTime;
            if (_untilNext > 0f) return false;
            _untilNext = interval; // 프레임이 끊겨도 한 번에 몰아서 떨어뜨리지 않는다
            return true;
        }
    }
}
