using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 물리 레이어 이름을 한곳에 모은다 (Project Settings > Tags and Layers와 일치해야 한다).
    /// PlayerBlocker는 Player와만 충돌한다 (Physics 충돌 매트릭스).
    /// </summary>
    public static class GameLayers
    {
        public const string Player = "Player";
        public const string PlayerBlocker = "PlayerBlocker";

        public static int PlayerBlockerMask => LayerMask.GetMask(PlayerBlocker);
    }
}
