namespace Game.Combat
{
    /// <summary>
    /// 회복초가 다시 자라는 규칙 (정책 HEAL-08). 타이머 없이 "다시 자라는 서버 시각"만 두고 볼 때마다 비교한다.
    /// 기본값 0은 자라 있는 상태라 행성에 도착했을 때 채워 넣을 것이 없다.
    /// 실행: 서버(판정), 모두(표시). 순수 C#.
    /// </summary>
    public static class HerbRules
    {
        /// <summary>지금 쓸 수 있게 자라 있나.</summary>
        public static bool IsGrown(double regrowAt, double now) => now >= regrowAt;

        /// <summary>지금 쓰면 언제 다시 자라나 (서버 시각).</summary>
        public static double RegrowAt(double now, double regrowSeconds) => now + regrowSeconds;
    }
}
