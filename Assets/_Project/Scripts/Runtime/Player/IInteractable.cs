namespace Game.Player
{
    /// <summary>
    /// 클릭해서 쓰는 물건 (우주선 문, 엔진, 상점, 작업대, 상자 …).
    /// 구현은 NetworkObject가 있는 오브젝트에 붙는다. 클라이언트는 요청만 보내고, 검증과 결과는 서버의 구현이 정한다.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>서버: 이 플레이어가 상호작용을 요청함. 거리·상태 검증은 구현이 직접 한다.</summary>
        void ServerInteract(PlayerAvatar player);
    }
}
