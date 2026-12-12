namespace Game.Combat
{
    /// <summary>
    /// 몬스터를 지금 하나 더 낼지. 행성에 아무도 없으면 내지 않는다 (둘 다 우주선 안이면 스폰 정지).
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class EnemySpawnRules
    {
        public static bool ShouldSpawn(int alive, int maxAlive, bool anyPlayerOnPlanet, double now, double nextSpawnTime) =>
            anyPlayerOnPlanet && alive < maxAlive && now >= nextSpawnTime;

        /// <summary>
        /// 다음 스폰 시각: 빈 행성에 누군가 막 내렸으면 첫 등장 지연을 다시 센다 (엘리트: 내리고 60초 뒤).
        /// </summary>
        public static double NextAfterLanding(double nextSpawnTime, bool wasOnPlanet, bool isOnPlanet, double now, float firstDelay) =>
            !wasOnPlanet && isOnPlanet ? System.Math.Max(nextSpawnTime, now + firstDelay) : nextSpawnTime;
    }
}
