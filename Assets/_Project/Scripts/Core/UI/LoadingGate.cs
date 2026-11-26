namespace Game.UI
{
    /// <summary>
    /// 로딩 화면을 보여야 하는가. 들어오는 도중의 중간 상태(씬 일부만 로드, 조명이 아직 행성 것이 아님,
    /// 캐릭터·외형 없음, 카메라가 메뉴 위치)를 가린다.
    /// 실행: 각자 로컬. 순수 C#.
    /// </summary>
    public static class LoadingGate
    {
        /// <param name="isConnecting">세션 만들기/참가 요청 중</param>
        /// <param name="isNetworkRunning">NetworkManager가 돌고 있음 (세션 또는 디버그 직접 접속)</param>
        /// <param name="isLocalPlayerReady">내 캐릭터가 스폰되고 외형까지 붙음</param>
        public static bool ShouldShow(bool isConnecting, bool isNetworkRunning, bool isLocalPlayerReady)
            => isConnecting || (isNetworkRunning && !isLocalPlayerReady);
    }
}
