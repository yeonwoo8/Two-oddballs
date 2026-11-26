using Game.Player;
using Unity.Mathematics;

namespace Game.Ship
{
    /// <summary>우주선 문으로 나가겠다는 요청의 판정 결과.</summary>
    public enum ExitRequestResult : byte
    {
        Ok,
        NotInShip,
        TooFar,
    }

    /// <summary>
    /// 우주선 문 나가기 요청 검증. 클라이언트가 보낸 요청은 믿지 않고 서버가 다시 확인한다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public static class ExitRequestRules
    {
        /// <summary>요청자의 위치 상태와 문까지 거리로 나가도 되는지 판정한다.</summary>
        public static ExitRequestResult Validate(PlayerPlace place, float3 playerPosition, float3 doorPosition, float interactRange)
        {
            if (place != PlayerPlace.InShip) return ExitRequestResult.NotInShip;

            float3 offset = playerPosition - doorPosition;
            offset.y = 0f; // 키 차이(문 중심 높이)는 거리에 넣지 않는다
            if (math.lengthsq(offset) > interactRange * interactRange) return ExitRequestResult.TooFar;

            return ExitRequestResult.Ok;
        }
    }
}
