namespace Game.Player
{
    /// <summary>플레이어가 지금 어디에 있는가. 서버가 정하고 동기화한다.</summary>
    public enum PlayerPlace : byte
    {
        InShip = 0,
        OnPlanet = 1,
    }
}
