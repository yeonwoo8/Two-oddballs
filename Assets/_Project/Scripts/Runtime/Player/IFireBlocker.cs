namespace Game.Player
{
    /// <summary>
    /// 지금 사격을 막는 것 (광맥 캐는 중, 나중에 다른 행동). <see cref="Game.Combat.PlayerShooter"/>가 모두 확인한다.
    /// 사격은 소유자가 시작하므로 소유자 컴퓨터에서 읽는다.
    /// </summary>
    public interface IFireBlocker
    {
        bool BlocksFire { get; }
    }
}
