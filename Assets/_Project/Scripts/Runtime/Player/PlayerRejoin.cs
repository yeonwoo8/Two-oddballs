using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>나갔다 들어와도 이어지는 플레이어 상태 한 벌. 서버 메모리에만 있다.</summary>
    public sealed class PlayerSnapshot
    {
        public int Health;
        public int[] Items;
        public PlayerUnlock Unlocks;
        public StockNet[] Stock;
    }

    /// <summary>
    /// 재접속 복구: 사라질 때 상태를 떠서 넘기고, 다시 스폰될 때 되돌린다. 누구의 것인지는 <c>PlayerSpawner</c>가 안다.
    /// 각 컴포넌트가 OnNetworkSpawn에서 처음 값을 넣은 뒤에 덮어써야 하므로 프리팹에서 그것들보다 아래에 둔다
    /// (PlayerPrefabTests가 확인). 스폰 메시지 전에 끝나 게스트에는 처음부터 되돌린 값이 간다 → 맞은 연출이 나오지 않는다.
    /// 실행: 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerUnlocks), typeof(PlayerShopStock))]
    public sealed class PlayerRejoin : NetworkBehaviour
    {
        private PlayerSnapshot _saved;
        private Action<PlayerSnapshot> _leaving;

        /// <summary>스폰 직전에 부른다. saved가 null이면 새로 시작하는 사람. 실행: 서버.</summary>
        public void ServerPrepare(PlayerSnapshot saved, Action<PlayerSnapshot> leaving)
        {
            _saved = saved;
            _leaving = leaving;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer || _saved == null) return;
            GetComponent<PlayerHealth>().ServerRestore(_saved.Health);
            GetComponent<PlayerInventory>().ServerRestore(_saved.Items);
            GetComponent<PlayerUnlocks>().ServerGrant(_saved.Unlocks);
            GetComponent<PlayerShopStock>().ServerRestore(_saved.Stock);
            _saved = null;
        }

        public override void OnNetworkPreDespawn()
        {
            if (!IsServer || _leaving == null) return;
            var health = GetComponent<PlayerHealth>();
            _leaving(new PlayerSnapshot
            {
                Health = health.IsDead ? health.Max : health.Current, // 죽은 채 나가면 부활한 것으로 친다 (가방은 이미 비었다)
                Items = GetComponent<PlayerInventory>().ServerSnapshot(),
                Unlocks = GetComponent<PlayerUnlocks>().Owned,
                Stock = GetComponent<PlayerShopStock>().ServerSnapshot(),
            });
            _leaving = null;
        }
    }
}
