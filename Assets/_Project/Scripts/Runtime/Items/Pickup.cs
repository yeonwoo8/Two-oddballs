using System;
using System.Collections.Generic;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 바닥에 떨어진 아이템 뭉치 하나 (아이템 종류당 하나, 개수를 들고 있다). 줍기는 서버가 판정한다 (<see cref="PlayerLooter"/>).
    /// 모양은 개수 단계로 각자 고른다 (<see cref="ItemData.GetPile"/>): 동기화는 아이템 번호와 개수뿐.
    /// 풀에서 재사용된다 (<see cref="PickupPool"/>): 상태는 OnNetworkSpawn에서 다시 맞춘다.
    /// 실행: 줍기·수명·정리 서버, 모양·통통 뜨기 모두.
    /// </summary>
    public sealed class Pickup : NetworkBehaviour
    {
        private static readonly List<Pickup> _active = new List<Pickup>();

        /// <summary>이 컴퓨터에 스폰된 뭉치들 (서버 줍기 판정이 훑는다).</summary>
        public static IReadOnlyList<Pickup> Active => _active;

        /// <summary>누군가 주웠다 (뭉치, 주운 플레이어, 주운 개수, 펫이 주웠나). 디스폰 직전. 연출용. 실행: 모두, 로컬.</summary>
        public static event Action<Pickup, PlayerAvatar, int, bool> Collected;

        [SerializeField] private ItemCatalog _catalog;
        [SerializeField] private LootSettings _settings;
        [Tooltip("모양 (메시·재질을 아이템에 맞게 바꾼다)")]
        [SerializeField] private Transform _visual;
        [SerializeField] private MeshFilter _meshFilter;
        [SerializeField] private MeshRenderer _meshRenderer;
        [Tooltip("통통 뜨는 높이 (m)와 빠르기")]
        [SerializeField] private float _bobHeight = 0.12f;
        [SerializeField] private float _bobSpeed = 2.5f;
        [SerializeField] private float _spinSpeed = 90f;
        [Tooltip("바닥에서 띄우는 높이 (m)")]
        [SerializeField] private float _hoverHeight = 0.35f;

        private readonly NetworkVariable<int> _itemId = new NetworkVariable<int>(-1);
        private readonly NetworkVariable<int> _count = new NetworkVariable<int>();
        private readonly NetworkVariable<PlayerPlace> _place = new NetworkVariable<PlayerPlace>(PlayerPlace.OnPlanet);
        private readonly List<PlayerAvatar> _serverDroppers = new List<PlayerAvatar>(2); // 가방에서 버린 사람들
        private double _serverSpawnedAt;
        private double _serverExpiresAt;
        private int _pendingItemId = -1;
        private int _pendingCount;
        private PlayerPlace _pendingPlace;
        private float _bobPhase;

        public int ItemId => _itemId.Value;
        public int Count => _count.Value;

        /// <summary>행성에 있나 우주선 안에 있나. 실행: 모두.</summary>
        public PlayerPlace Place => _place.Value;
        public ItemData Item => _catalog.Get(_itemId.Value);

        /// <summary>지금 보이는 모양 (날아가는 연출이 복사한다).</summary>
        public Transform Visual => _visual;
        public Mesh VisualMesh => _meshFilter.sharedMesh;
        public Material VisualMaterial => _meshRenderer.sharedMaterial;

        /// <summary>
        /// 스폰 전에 내용을 정한다. 값은 OnNetworkSpawn에서 동기화 변수에 쓴다
        /// (스폰 전에 쓰면 NGO가 경고한다. OnNetworkSpawn 안에서 쓴 값은 첫 스폰 메시지에 같이 간다). 실행: 서버.
        /// </summary>
        public void ServerInit(int itemId, int count, PlayerPlace place)
        {
            _pendingItemId = itemId;
            _pendingCount = count;
            _pendingPlace = place;
            _serverDroppers.Clear(); // 풀에서 재사용
        }

        /// <summary>이 사람이 가방에서 버린 것으로 표시한다 (그 사람의 펫은 되줍지 않는다). 실행: 서버.</summary>
        public void ServerMarkDroppedBy(PlayerAvatar dropper)
        {
            if (!_serverDroppers.Contains(dropper)) _serverDroppers.Add(dropper);
        }

        /// <summary>이 사람이 버린 것이 섞여 있나. 실행: 서버.</summary>
        public bool ServerWasDroppedBy(PlayerAvatar player) => _serverDroppers.Contains(player);

        /// <summary>떨어진 지 몇 초인가. 실행: 서버.</summary>
        public double ServerAge(double now) => now - _serverSpawnedAt;

        public override void OnNetworkSpawn()
        {
            _itemId.OnValueChanged += HandleChanged;
            _count.OnValueChanged += HandleChanged;
            _active.Add(this);
            _bobPhase = UnityEngine.Random.value * Mathf.PI * 2f; // 표시용 로컬 랜덤 (판정과 무관)
            if (IsServer)
            {
                _itemId.Value = _pendingItemId;
                _count.Value = _pendingCount;
                _place.Value = _pendingPlace;
                _serverSpawnedAt = NetworkManager.ServerTime.Time;
                _serverExpiresAt = _serverSpawnedAt + _settings.Lifetime;
            }
            ApplyVisual();
        }

        public override void OnNetworkDespawn()
        {
            _itemId.OnValueChanged -= HandleChanged;
            _count.OnValueChanged -= HandleChanged;
            _active.Remove(this);
        }

        private void HandleChanged(int previous, int current) => ApplyVisual();

        // 모두: 개수 단계에 맞는 모양
        private void ApplyVisual()
        {
            ItemData item = Item;
            if (item == null) return;
            item.GetPile(_count.Value, out Mesh mesh, out float scale);
            _meshFilter.sharedMesh = mesh;
            _meshRenderer.sharedMaterial = item.PileMaterial;
            _visual.localScale = item.PileBaseScale * scale;
        }

        private void Update()
        {
            if (!IsSpawned) return;

            // 모두: 통통 뜨며 돈다
            float t = Time.time;
            _visual.localPosition = new Vector3(0f, _hoverHeight + Mathf.Sin(t * _bobSpeed + _bobPhase) * _bobHeight, 0f);
            _visual.localRotation = Quaternion.Euler(0f, t * _spinSpeed + _bobPhase * Mathf.Rad2Deg, 0f);

            // 서버: 정리
            if (!IsServer) return;
            if (DropRules.ShouldRemove(_place.Value, NetworkManager.ServerTime.Time, _serverExpiresAt, PlayerAvatar.AnyOnPlanet()))
                NetworkObject.Despawn(destroy: true); // 풀로 돌아간다
        }

        /// <summary>같은 아이템을 더 얹는다 (가방에서 떨어뜨리기). 수명도 다시 센다. 실행: 서버.</summary>
        public void ServerAdd(int count)
        {
            if (!IsServer || count <= 0) return;
            _count.Value += count;
            _serverExpiresAt = NetworkManager.ServerTime.Time + _settings.Lifetime;
        }

        /// <summary>
        /// 주웠다: 모두에게 알리고(연출) 개수를 줄인다. 다 가져갔으면 디스폰. 실행: 서버.
        /// </summary>
        public void ServerTake(int taken, PlayerAvatar picker, bool byPet = false)
        {
            if (taken <= 0) return;
            CollectedRpc(picker.NetworkObject, taken, byPet); // 디스폰 전에 보낸다
            _count.Value -= taken;
            if (_count.Value <= 0) NetworkObject.Despawn(destroy: true);
        }

        [Rpc(SendTo.Everyone)]
        private void CollectedRpc(NetworkObjectReference picker, int taken, bool byPet)
        {
            if (!picker.TryGet(out NetworkObject pickerObject)) return;
            if (pickerObject.TryGetComponent(out PlayerAvatar avatar)) Collected?.Invoke(this, avatar, taken, byPet);
        }
    }
}
