using System;
using System.Collections.Generic;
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
        private static readonly List<PlayerAvatar> _all = new List<PlayerAvatar>();

        /// <summary>
        /// 이 컴퓨터에 스폰된 모든 플레이어 (서버에서는 접속한 전원). 위치 상태(<see cref="Location"/>)가 캐싱돼 있어
        /// 매 프레임 플레이어를 훑는 코드가 GetComponent 없이 읽을 수 있다.
        /// </summary>
        public static IReadOnlyList<PlayerAvatar> All => _all;

        /// <summary>이 클라이언트가 조종하는 플레이어가 스폰됨.</summary>
        public static event Action<PlayerAvatar> LocalPlayerSpawned;
        /// <summary>이 클라이언트가 조종하는 플레이어가 사라짐.</summary>
        public static event Action<PlayerAvatar> LocalPlayerDespawned;

        /// <summary>우주선 안/행성 상태와 순간이동.</summary>
        public PlayerLocation Location { get; private set; }

        /// <summary>이동 (순간이동 이벤트를 카메라가 구독).</summary>
        public PlayerMovement Movement { get; private set; }

        /// <summary>체력·사망·부활 (몬스터 공격·HUD가 매 프레임 GetComponent 없이 읽는다).</summary>
        public PlayerHealth Health { get; private set; }

        /// <summary>들고 있는 인벤토리.</summary>
        public PlayerInventory Inventory { get; private set; }

        /// <summary>구르기 (무적·쿨타임).</summary>
        public PlayerRoller Roller { get; private set; }

        /// <summary>자석펫 (안 샀어도 컴포넌트는 있다).</summary>
        public PlayerMagnetPet MagnetPet { get; private set; }

        /// <summary>행성 위에 플레이어가 한 명이라도 있나 (매 프레임 불려도 할당 없음).</summary>
        public static bool AnyOnPlanet()
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].Location.Place == PlayerPlace.OnPlanet) return true;
            return false;
        }

        /// <summary>이 클라이언트가 조종하는 플레이어 (아직 없으면 null). HUD가 스폰 이벤트를 놓쳤을 때 쓴다.</summary>
        public static PlayerAvatar FindLocal()
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].IsOwner) return _all[i];
            return null;
        }

        private void Awake()
        {
            Location = GetComponent<PlayerLocation>();
            Movement = GetComponent<PlayerMovement>();
            Health = GetComponent<PlayerHealth>();
            Inventory = GetComponent<PlayerInventory>();
            Roller = GetComponent<PlayerRoller>();
            MagnetPet = GetComponent<PlayerMagnetPet>();
        }

        public override void OnNetworkSpawn()
        {
            _all.Add(this);
            Debug.Log($"[PlayerAvatar] spawn owner={OwnerClientId} isOwner={IsOwner} scene={gameObject.scene.name}");
            if (IsOwner) LocalPlayerSpawned?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            _all.Remove(this);
            if (IsOwner) LocalPlayerDespawned?.Invoke(this);
        }
    }
}
