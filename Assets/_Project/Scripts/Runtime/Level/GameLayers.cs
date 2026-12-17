using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 물리 레이어 이름을 한곳에 모은다 (Project Settings > Tags and Layers와 일치해야 한다).
    /// PlayerBlocker는 Player와만 충돌한다 (Physics 충돌 매트릭스).
    /// Enemy는 몬스터 몸(길을 막는 캡슐). 구르는 플레이어만 통과한다 (<see cref="Game.Player.RollSettings"/>).
    /// </summary>
    public static class GameLayers
    {
        public const string Player = "Player";
        public const string PlayerBlocker = "PlayerBlocker";
        public const string Enemy = "Enemy";

        public static int PlayerBlockerMask => LayerMask.GetMask(PlayerBlocker);
    }
}
