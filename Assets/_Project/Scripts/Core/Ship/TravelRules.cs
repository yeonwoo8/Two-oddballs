using Unity.Mathematics;

namespace Game.Ship
{
    /// <summary>행성 이동 단계. 서버가 정해 동기화한다.</summary>
    public enum TravelPhase : byte
    {
        /// <summary>행성에 머무는 중 (문 열림).</summary>
        Idle,
        /// <summary>출발 예고 (문 잠김, 되돌릴 수 없음).</summary>
        Countdown,
        /// <summary>행성을 바꾸는 중 (화면을 덮는다).</summary>
        Flying,
    }

    /// <summary>출발 요청 판정 결과.</summary>
    public enum LaunchResult : byte
    {
        Ok,
        AlreadyTraveling,
        /// <summary>지금이 마지막 행성.</summary>
        NoNextPlanet,
        GaugeNotFull,
        /// <summary>아직 행성에 있는 사람이 있음.</summary>
        NotAllAboard,
        /// <summary>요청한 사람이 엔진 앞에 없음 (우주선 밖, 멀리, 부활 대기).</summary>
        NotAtEngine,
    }

    /// <summary>
    /// 다음 행성으로 출발하는 규칙: 게이지 100% + 전원 우주선 안 + 다음 행성이 있음. 카운트다운은 서버 시각으로 계산한다.
    /// 실행: 판정 서버, 같은 함수로 HUD 안내는 모두. 순수 C#.
    /// </summary>
    public static class TravelRules
    {
        /// <summary>지금 출발할 수 있는 상태인가 (누가 눌렀는지와 무관).</summary>
        public static LaunchResult Check(TravelPhase phase, int planetIndex, int planetCount, bool gaugeFull, int playerCount, int playersOnPlanet)
        {
            if (phase != TravelPhase.Idle) return LaunchResult.AlreadyTraveling;
            if (!gaugeFull) return LaunchResult.GaugeNotFull;
            if (!HasNext(planetIndex, planetCount)) return LaunchResult.NoNextPlanet;
            if (playerCount <= 0 || playersOnPlanet > 0) return LaunchResult.NotAllAboard;
            return LaunchResult.Ok;
        }

        public static bool HasNext(int planetIndex, int planetCount) => planetIndex >= 0 && planetIndex + 1 < planetCount;

        /// <summary>이동 중에는 문이 잠긴다: 내릴 행성이 아직 없다.</summary>
        public static bool IsDoorLocked(TravelPhase phase) => phase != TravelPhase.Idle;

        /// <summary>화면에 보일 남은 초 (3, 2, 1, 0).</summary>
        public static int SecondsLeft(double launchAt, double now) => math.max(0, (int)math.ceil(launchAt - now));

        /// <summary>도착 처리를 해도 되나: 모두 로딩이 끝났고, 비행 연출의 최소 시간도 지났다.</summary>
        public static bool CanArrive(bool planetReady, double flyingSince, double now, float minFlySeconds) =>
            planetReady && now - flyingSince >= minFlySeconds;
    }
}
