using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 플레이어 오브젝트의 진입점. 로컬 소유자가 생기고 사라질 때를 알린다 (카메라·HUD가 구독).
    /// 플레이어 상태는 이 오브젝트(플레이어당 1개)에 붙는다. 싱글톤 없음.
    /// 실행: 모두. 이벤트는 소유자 쪽에서만 발생.
    /// </summary>
    public sealed class PlayerAvatar : NetworkBehaviour
    {
        /// <summary>이 클라이언트가 조종하는 플레이어가 스폰됨.</summary>
        public static event Action<PlayerAvatar> LocalPlayerSpawned;
        /// <summary>이 클라이언트가 조종하는 플레이어가 사라짐.</summary>
        public static event Action<PlayerAvatar> LocalPlayerDespawned;

        public override void OnNetworkSpawn()
        {
            Debug.Log($"[PlayerAvatar] spawn owner={OwnerClientId} isOwner={IsOwner} scene={gameObject.scene.name}");
            if (IsOwner) LocalPlayerSpawned?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) LocalPlayerDespawned?.Invoke(this);
        }
    }
}
