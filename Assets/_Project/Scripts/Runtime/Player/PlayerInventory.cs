using System;
using Game.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 플레이어별 인벤토리. 규칙은 <see cref="Inventory"/>(순수 C#)를 서버가 쓰고, 아이템 종류별 개수만 NetworkList로 동기화한다
    /// (목록의 자리 = <see cref="ItemCatalog"/> 번호). 바뀐 종류만 전송된다.
    /// 죽으면 비운다 (<see cref="PlayerHealth"/>).
    /// 실행: 넣기·꺼내기·비우기 서버, 읽기(HUD·연출) 모두.
    /// </summary>
    public sealed class PlayerInventory : NetworkBehaviour
    {
        [SerializeField] private ItemCatalog _catalog;

        private readonly NetworkList<int> _counts = new NetworkList<int>();
        private Inventory _server;

        /// <summary>개수가 바뀜. 실행: 모두, 로컬.</summary>
        public event Action Changed;

        public ItemCatalog Catalog => _catalog;

        public override void OnNetworkSpawn()
        {
            _counts.OnListChanged += HandleListChanged;
            if (!IsServer) return;
            var limits = new int[_catalog.Count];
            for (int i = 0; i < limits.Length; i++) limits[i] = LimitOf(i);
            _server = new Inventory(limits);
            _counts.Clear();
            for (int i = 0; i < _server.Kinds; i++)
            {
                ItemData item = _catalog.Get(i);
                if (item != null) _server.Add(i, item.StartAmount); // 시작 골드. 사망(ServerClear) 뒤에는 다시 주지 않는다
                _counts.Add(_server.Count(i));
            }
        }

        public override void OnNetworkDespawn() => _counts.OnListChanged -= HandleListChanged;

        /// <summary>넣는다. 반환: 실제로 들어간 개수. 실행: 서버.</summary>
        public int ServerAdd(int itemId, int count)
        {
            if (!IsServer || _server == null) return 0;
            int added = _server.Add(itemId, count);
            if (added > 0) _counts[itemId] = _server.Count(itemId);
            return added;
        }

        /// <summary>이 아이템 개수. 실행: 서버.</summary>
        public int ServerCount(int itemId) => _server != null ? _server.Count(itemId) : 0;

        /// <summary>꺼낸다 (엔진·상점). 모자라면 아무것도 안 꺼내고 false. 실행: 서버.</summary>
        public bool ServerRemove(int itemId, int count)
        {
            if (!IsServer || _server == null || count <= 0 || !_server.TryRemove(itemId, count)) return false;
            _counts[itemId] = _server.Count(itemId);
            return true;
        }

        /// <summary>지금 든 것 전부 (재접속용 사본). 실행: 서버.</summary>
        public int[] ServerSnapshot()
        {
            var counts = new int[_server.Kinds];
            for (int i = 0; i < counts.Length; i++) counts[i] = _server.Count(i);
            return counts;
        }

        /// <summary>든 것을 통째로 바꾼다 (재접속: 시작 골드 대신 나갈 때 들고 있던 것). 실행: 서버.</summary>
        public void ServerRestore(int[] counts)
        {
            if (!IsServer || _server == null) return;
            _server.Clear();
            for (int i = 0; i < _server.Kinds; i++)
            {
                if (i < counts.Length) _server.Add(i, counts[i]);
                _counts[i] = _server.Count(i);
            }
        }

        /// <summary>이 아이템 개수 (동기화된 값, HUD·연출용). 실행: 모두.</summary>
        public int CountSynced(int itemId) => itemId >= 0 && itemId < _counts.Count ? _counts[itemId] : 0;

        /// <summary>이 아이템을 몇 개까지 들 수 있나 (0 = 상한 없음). 실행: 모두.</summary>
        public int LimitOf(int itemId)
        {
            ItemData item = _catalog.Get(itemId);
            return item != null ? item.CarryLimit : 0;
        }

        /// <summary>전부 비움 (사망). 실행: 서버.</summary>
        public void ServerClear()
        {
            if (!IsServer || _server == null) return;
            _server.Clear();
            for (int i = 0; i < _counts.Count; i++)
                if (_counts[i] != 0) _counts[i] = 0;
        }

        private void HandleListChanged(NetworkListEvent<int> change) => Changed?.Invoke();
    }
}
