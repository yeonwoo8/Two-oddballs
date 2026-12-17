namespace Game.Player
{
    /// <summary>
    /// 지금 구르기를 막는 것 (엔진 앞 줌 등). <see cref="PlayerRoller"/>가 모두 확인한다.
    /// 채굴처럼 "구르면 그만두는" 행동은 막지 않고 스스로 <see cref="PlayerRoller.IsRolling"/>을 보고 멈춘다.
    /// 실행: 소유자.
    /// </summary>
    public interface IRollBlocker
    {
        bool BlocksRoll { get; }
    }
}
