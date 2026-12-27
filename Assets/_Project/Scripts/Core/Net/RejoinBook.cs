using System.Collections.Generic;

namespace Game.Net
{
    /// <summary>
    /// 나간 사람의 상태를 적어 두었다가 같은 사람이 다시 들어오면 돌려주는 장부 (정책 SESSION).
    /// 접속 번호는 들어올 때마다 바뀌므로 Player ID로 알아본다. 방이 열려 있는 동안만 메모리에 둔다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public sealed class RejoinBook<TState>
    {
        private readonly Dictionary<ulong, string> _connected = new Dictionary<ulong, string>();
        private readonly Dictionary<string, TState> _saved = new Dictionary<string, TState>();
        private readonly ulong _hostClient;

        /// <param name="hostClient">호스트의 접속 번호. 이 사람의 ID는 남이 가져갈 수 없다.</param>
        public RejoinBook(ulong hostClient) => _hostClient = hostClient;

        /// <summary>
        /// 접속한 사람의 ID를 적는다. ID가 없거나 호스트의 것이면 적지 않는다 (= 새 사람).
        /// 반환: 같은 ID의 예전 연결이 아직 남아 있어 끊어야 하면 true (튕긴 사람이 호스트가 알아채기 전에 돌아온 경우).
        /// </summary>
        public bool Enter(ulong client, string playerId, out ulong staleClient)
        {
            staleClient = 0;
            if (string.IsNullOrEmpty(playerId)) return false;

            bool isStale = false;
            foreach (KeyValuePair<ulong, string> other in _connected)
            {
                if (other.Key == client || other.Value != playerId) continue;
                if (other.Key == _hostClient) return false;
                staleClient = other.Key;
                isStale = true;
            }
            _connected[client] = playerId;
            return isStale;
        }

        /// <summary>이 접속의 Player ID. 모르면 null.</summary>
        public string IdOf(ulong client) => _connected.TryGetValue(client, out string id) ? id : null;

        /// <summary>끊김. 적어 둔 상태는 남는다.</summary>
        public void Leave(ulong client) => _connected.Remove(client);

        /// <summary>나가는 사람의 상태를 적는다.</summary>
        public void Save(string playerId, TState state)
        {
            if (!string.IsNullOrEmpty(playerId)) _saved[playerId] = state;
        }

        /// <summary>적어 둔 상태를 꺼낸다. 한 번 꺼내면 지워진다.</summary>
        public bool TryTake(string playerId, out TState state)
        {
            state = default;
            return !string.IsNullOrEmpty(playerId) && _saved.TryGetValue(playerId, out state) && _saved.Remove(playerId);
        }

        /// <summary>새 방: 모두 지운다.</summary>
        public void Clear()
        {
            _connected.Clear();
            _saved.Clear();
        }
    }
}
