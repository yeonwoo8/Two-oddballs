namespace Game.Player
{
    /// <summary>
    /// 이동 속도 배율을 주는 것 (조준 중 느려짐, 나중에 Y2 저속·늪). <see cref="PlayerMovement"/>가 모두 곱한다.
    /// 이동은 소유자 권한이라 소유자 컴퓨터에서 읽는다.
    /// </summary>
    public interface IMoveSpeedModifier
    {
        /// <summary>1이면 그대로, 0.6이면 60% 속도.</summary>
        float SpeedMultiplier { get; }
    }
}
