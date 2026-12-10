using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>걸림 감지 상태: 기준 위치와 그때 시각.</summary>
    public struct StuckState
    {
        public float2 Anchor;
        public double AnchorTime;
    }

    /// <summary>
    /// 움직이려는데 일정 시간 동안 거의 못 움직였으면 "걸림". 걸리면 이동 쪽이 다음 꺾이는 점으로 넘기고 경로를 다시 구한다.
    /// 일부러 멈춘 상태(대상 옆, 공격 예고 중)는 걸림이 아니다.
    /// 실행: 서버(몬스터 이동). 순수 C#.
    /// </summary>
    public static class StuckRules
    {
        /// <summary>이번 갱신에서 걸림으로 판정되면 true (한 번 알리고 다시 잰다).</summary>
        public static bool Update(ref StuckState s, float2 position, double now, bool wantsToMove, float minDistance, float window)
        {
            // 멈춰 있으려는 중이거나 충분히 움직였으면 기준을 새로 잡는다
            if (!wantsToMove || math.distancesq(position, s.Anchor) >= minDistance * minDistance)
            {
                s.Anchor = position;
                s.AnchorTime = now;
                return false;
            }
            if (now - s.AnchorTime < window) return false;

            s.Anchor = position; // 매 프레임 걸림이 반복되지 않게
            s.AnchorTime = now;
            return true;
        }
    }
}
