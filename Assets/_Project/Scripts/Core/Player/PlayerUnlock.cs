using System;

namespace Game.Player
{
    /// <summary>
    /// 한 번 얻으면 죽어도 유지되는 것 (비트 하나씩). 네트워크로는 이 값 하나만 보낸다.
    /// 에셋에 숫자로 저장되므로 이미 있는 값은 바꾸지 않고 뒤에 추가한다.
    /// </summary>
    [Flags]
    public enum PlayerUnlock : ushort
    {
        None = 0,
        MagnetPet = 1 << 0,
    }
}
