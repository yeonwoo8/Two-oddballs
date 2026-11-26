using System;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 플레이어가 우주선 안인지 행성인지(서버가 정해 동기화)와, 서버 → 소유자 순간이동 요청.
    /// 이동은 소유자 권한이라 서버가 직접 옮기지 않고 소유자에게 "여기로 가라"고 보낸다.
    /// 실행: 상태는 서버가 쓰고 모두 읽음. 순간이동은 서버 → 소유자.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerLocation : NetworkBehaviour
    {
        private readonly NetworkVariable<PlayerPlace> _place = new NetworkVariable<PlayerPlace>(PlayerPlace.InShip);
        private PlayerMovement _movement;

        /// <summary>장소가 바뀜 (이전, 현재). 실행: 모두, 로컬.</summary>
        public event Action<PlayerPlace, PlayerPlace> PlaceChanged;

        /// <summary>지금 장소.</summary>
        public PlayerPlace Place => _place.Value;

        private void Awake() => _movement = GetComponent<PlayerMovement>();

        public override void OnNetworkSpawn() => _place.OnValueChanged += HandlePlaceChanged;
        public override void OnNetworkDespawn() => _place.OnValueChanged -= HandlePlaceChanged;

        /// <summary>서버 전용: 장소를 바꾸고 소유자에게 해당 위치로 순간이동하라고 보낸다.</summary>
        public void ServerMoveTo(Vector3 position, Quaternion rotation, PlayerPlace place)
        {
            if (!IsServer)
            {
                Debug.LogError("[PlayerLocation] 장소 변경은 서버만");
                return;
            }

            _place.Value = place;
            TeleportOwnerRpc(position, rotation);
        }

        // 소유자: 자기 캐릭터를 옮긴다 (NetworkTransform이 다른 클라에 순간이동으로 전한다)
        [Rpc(SendTo.Owner)]
        private void TeleportOwnerRpc(Vector3 position, Quaternion rotation) => _movement.Warp(position, rotation);

        private void HandlePlaceChanged(PlayerPlace previous, PlayerPlace current) => PlaceChanged?.Invoke(previous, current);
    }
}
