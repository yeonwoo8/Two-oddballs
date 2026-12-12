using System.Collections.Generic;

namespace Game.Net
{
    /// <summary>
    /// 접속과 씬 교체가 겹치지 않게 하는 문. 둘이 겹치면 들어오던 클라가 씬을 놓쳐 못 들어오거나, 이동이 끝나지 않는다.
    ///   씬을 바꾸는 중 → 새 접속은 승인을 기다린다.
    ///   누가 들어오는 중 → 씬 교체가 기다린다.
    /// 실행: 서버. 순수 C#.
    /// </summary>
    public sealed class JoinGate
    {
        private readonly HashSet<ulong> _joining = new HashSet<ulong>();

        /// <summary>씬을 바꾸는 중인가.</summary>
        public bool IsChangingScenes { get; private set; }

        /// <summary>승인됐지만 아직 씬을 다 받지 못한 사람이 있나.</summary>
        public bool IsAnyoneJoining => _joining.Count > 0;

        /// <summary>들어오는 중인 사람들 (너무 오래 걸리면 내보낼 때).</summary>
        public IReadOnlyCollection<ulong> Joining => _joining;

        /// <summary>씬 교체를 시작한다: 이때부터 새 접속은 기다린다.</summary>
        public void BeginSceneChange() => IsChangingScenes = true;

        /// <summary>씬 교체가 끝남: 기다리던 접속을 받아도 된다.</summary>
        public void EndSceneChange() => IsChangingScenes = false;

        /// <summary>접속을 지금 승인해도 되나. 되면 들어오는 중으로 적는다.</summary>
        public bool TryAdmit(ulong clientId)
        {
            if (IsChangingScenes) return false;
            _joining.Add(clientId);
            return true;
        }

        /// <summary>다 들어왔거나 끊김.</summary>
        public void Settle(ulong clientId) => _joining.Remove(clientId);

        /// <summary>세션이 끝남.</summary>
        public void Reset()
        {
            _joining.Clear();
            IsChangingScenes = false;
        }
    }
}
