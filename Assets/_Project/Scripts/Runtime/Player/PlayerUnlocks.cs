using System;
using Unity.Netcode;

namespace Game.Player
{
    /// <summary>
    /// 플레이어별 영구 해금 (자석펫 …). 죽으면 비우는 <see cref="PlayerInventory"/>와 수명이 달라 따로 둔다.
    /// 방이 열려 있는 동안 유지된다 (나갔다 들어오면 <see cref="PlayerRejoin"/>이 되돌린다. 저장은 아직 없음).
    /// 실행: 주기 서버, 읽기 모두.
    /// </summary>
    public sealed class PlayerUnlocks : NetworkBehaviour
    {
        private readonly NetworkVariable<PlayerUnlock> _owned = new NetworkVariable<PlayerUnlock>();

        /// <summary>해금이 늘어남. 실행: 모두, 로컬.</summary>
        public event Action Changed;

        public override void OnNetworkSpawn() => _owned.OnValueChanged += HandleChanged;
        public override void OnNetworkDespawn() => _owned.OnValueChanged -= HandleChanged;

        /// <summary>가진 해금 전부. 실행: 모두.</summary>
        public PlayerUnlock Owned => _owned.Value;

        /// <summary>이 해금을 가졌나. 실행: 모두.</summary>
        public bool Has(PlayerUnlock unlock) => unlock != PlayerUnlock.None && (_owned.Value & unlock) == unlock;

        /// <summary>해금을 준다. 이미 있으면 그대로. 실행: 서버.</summary>
        public void ServerGrant(PlayerUnlock unlock)
        {
            if (IsServer) _owned.Value |= unlock;
        }

        private void HandleChanged(PlayerUnlock previous, PlayerUnlock current) => Changed?.Invoke();
    }
}
