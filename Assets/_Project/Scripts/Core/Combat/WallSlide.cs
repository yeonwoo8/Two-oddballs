using Unity.Mathematics;

namespace Game.Combat
{
    /// <summary>
    /// 벽에 막힌 이동을 벽 따라 미끄러지게: "벽 안쪽으로 들어가는 성분"만 빼고 벽과 나란한 성분은 남긴다.
    /// 막히면 그 자리에 멈추던 문제(모서리에 박혀 못 빠져나옴)를 막는다.
    /// 실행: 서버(몬스터 이동). 순수 C#.
    /// </summary>
    public static class WallSlide
    {
        /// <param name="step">가려던 이동 (XZ)</param>
        /// <param name="wallNormal">벽이 걸을 수 있는 쪽을 보는 방향 (단위 벡터)</param>
        public static float2 Project(float2 step, float2 wallNormal)
        {
            float into = math.dot(step, wallNormal);
            return into < 0f ? step - wallNormal * into : step; // 벽 쪽으로 가는 만큼만 지운다
        }
    }
}
