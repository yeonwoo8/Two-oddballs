using Game.Player;
using Unity.Mathematics;

namespace Game.Ship
{
    /// <summary>행성에서 우주선으로 돌아가겠다는 요청의 판정 결과.</summary>
    public enum ReturnRequestResult : byte
    {
        Ok,
        NotOnPlanet,
        Dead,
        /// <summary>행성에 우주선 귀환 지점이 없음.</summary>
        NoReturnPoint,
        TooFar,
    }

    /// <summary>
    /// 우주선 귀환(우주선 앞에서 E) 검증. 클라이언트 요청은 믿지 않고 서버가 위치·상태를 다시 확인한다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class ReturnRequestRules
    {
        /// <summary>요청자의 장소·사망 여부·귀환 지점까지 XZ 거리로 들어가도 되는지 판정한다.</summary>
        /// <param name="range">허용 거리 (서버 여유 포함).</param>
        public static ReturnRequestResult Validate(PlayerPlace place, bool isDead, bool hasReturnPoint,
            float3 playerPosition, float3 returnPoint, float range)
        {
            if (place != PlayerPlace.OnPlanet) return ReturnRequestResult.NotOnPlanet;
            if (isDead) return ReturnRequestResult.Dead;
            if (!hasReturnPoint) return ReturnRequestResult.NoReturnPoint;

            float3 offset = playerPosition - returnPoint;
            offset.y = 0f; // 높이 차이는 보지 않는다 (탄과 같은 XZ 평면)
            if (math.lengthsq(offset) > range * range) return ReturnRequestResult.TooFar;

            return ReturnRequestResult.Ok;
        }
    }
}
