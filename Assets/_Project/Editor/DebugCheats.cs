using Game.Player;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// 플레이하며 시험할 때 쓰는 메뉴 (Tools > Debug). 시작 골드 같은 실제 규칙은 건드리지 않는다.
    /// 실행: 에디터 전용, 호스트 쪽 창에서만 (골드는 서버가 준다). 빌드에는 들어가지 않는다.
    /// </summary>
    public static class DebugCheats
    {
        private const string GoldMenu = "Tools/Debug/Give 500 Gold";
        private const int GoldAmount = 500;

        [MenuItem(GoldMenu)]
        private static void GiveGold()
        {
            int players = 0;
            foreach (PlayerAvatar player in PlayerAvatar.All)
            {
                PlayerInventory bag = player.Inventory;
                for (int i = 0; i < bag.Catalog.Count; i++)
                    if (bag.Catalog.Get(i).StartAmount > 0 && bag.ServerAdd(i, GoldAmount) > 0) players++; // 시작할 때 받는 아이템 = 골드
            }
            if (players > 0) Debug.Log($"[DebugCheats] {players}명에게 골드 {GoldAmount}");
            else Debug.LogWarning("[DebugCheats] 줄 사람이 없음 (방이 열린 뒤 호스트 창에서 누른다)");
        }

        [MenuItem(GoldMenu, true)]
        private static bool CanGiveGold() => EditorApplication.isPlaying;
    }
}
