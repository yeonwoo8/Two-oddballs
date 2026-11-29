using Unity.Mathematics;

namespace Game.Player
{
    /// <summary>
    /// 캐릭터가 어느 방향을 바라볼지. 행성에서는 트윈스틱처럼 항상 조준(커서) 방향, 우주선 안에서는 이동 방향.
    /// 탄이 등 뒤에서 나가지 않고, 동료가 내 조준 방향을 볼 수 있다.
    /// 실행: 소유자. 순수 C#.
    /// </summary>
    public static class FacingRule
    {
        /// <summary>바라볼 수평 방향 (XZ). 바꿀 이유가 없으면 0 벡터 → 지금 방향 유지.</summary>
        /// <param name="moveDirection">이번 프레임 이동 방향 (XZ, 멈춤이면 0)</param>
        /// <param name="hasAim">조준 방향이 유효한가 (커서가 캐릭터 바로 위면 false)</param>
        /// <param name="aimDirection">조준 방향 (XZ)</param>
        public static float2 TargetDirection(PlayerPlace place, float2 moveDirection, bool hasAim, float2 aimDirection)
        {
            if (place == PlayerPlace.OnPlanet && hasAim && math.lengthsq(aimDirection) > 1e-6f)
                return math.normalize(aimDirection);

            if (math.lengthsq(moveDirection) > 1e-6f)
                return math.normalize(moveDirection);

            return float2.zero;
        }

        /// <summary>지금 조준 회전 속도를 써야 하는가 (행성에서 조준 중이면 빠르게 돈다).</summary>
        public static bool UsesAimTurnSpeed(PlayerPlace place, bool hasAim) => place == PlayerPlace.OnPlanet && hasAim;
    }
}
