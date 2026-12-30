using Game.Player;
using Unity.Netcode;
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
            if (!IsHostReady())
            {
                Debug.LogWarning("[DebugCheats] 아직 줄 수 없음 (방이 열린 뒤 호스트 창에서 누른다)");
                return;
            }
            int players = 0;
            foreach (PlayerAvatar player in PlayerAvatar.All)
            {
                PlayerInventory bag = player.Inventory;
                for (int i = 0; i < bag.Catalog.Count; i++)
                    if (bag.Catalog.Get(i).StartAmount > 0 && bag.ServerAdd(i, GoldAmount) > 0) players++; // 시작할 때 받는 아이템 = 골드
            }
            Debug.Log($"[DebugCheats] {players}명에게 골드 {GoldAmount}");
        }

        [MenuItem(GoldMenu, true)]
        private static bool CanGiveGold() => EditorApplication.isPlaying && IsHostReady();

        // 접속 중이거나 게스트 창이면 메뉴가 회색이다
        private static bool IsHostReady()
        {
            NetworkManager network = NetworkManager.Singleton;
            return network != null && network.IsServer && PlayerAvatar.All.Count > 0;
        }
    }
}
