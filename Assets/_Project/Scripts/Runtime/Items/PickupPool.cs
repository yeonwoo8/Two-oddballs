using Game.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Pool;

namespace Game.Combat
{
    /// <summary>
    /// 바닥 뭉치 풀 (CLAUDE.md: 자주 생기고 사라지는 네트워크 오브젝트는 풀링).
    /// <see cref="INetworkPrefabInstanceHandler"/>로 등록해 클라이언트도 스폰/디스폰 때 같은 풀을 쓴다.
    /// 서버는 <see cref="ServerSpawn"/>으로 꺼내 내용을 정한 뒤 스폰한다 (스폰 전에 정해야 클라에 처음부터 맞는 값이 간다).
    /// 뭉치는 이 풀이 있는 씬(Bootstrap)에 산다 → 행성 씬과 무관하게 남으므로 정리는 <see cref="Pickup"/>이 직접 한다.
    /// 실행: 서버·클라 모두 (Bootstrap에 하나).
    /// </summary>
    public sealed class PickupPool : MonoBehaviour, INetworkPrefabInstanceHandler
    {
        [SerializeField] private Pickup _prefab;
        [SerializeField, Min(0)] private int _prewarm = 8;

        private ObjectPool<Pickup> _pool;
        private NetworkManager _registeredWith;

        /// <summary>지금 쓰는 풀 (Bootstrap에 하나). 몬스터 드롭이 꺼내 쓴다.</summary>
        public static PickupPool Current { get; private set; }

        private void Awake()
        {
            Current = this;
            _pool = new ObjectPool<Pickup>(Create,
                p => p.gameObject.SetActive(true),
                p => p.gameObject.SetActive(false),
                p => Object.Destroy(p.gameObject),
                collectionCheck: false, defaultCapacity: _prewarm);
        }

        private void Start()
        {
            // 미리 만들기는 씬 로드가 끝난 뒤(Start)에: 로드 중(Awake)에 만든 NetworkObject는 NGO가 "씬에 배치된 것"으로 보고
            // 처음 스폰할 때 경고한다
            var warm = new Pickup[_prewarm];
            for (int i = 0; i < _prewarm; i++) warm[i] = _pool.Get();
            for (int i = 0; i < _prewarm; i++) _pool.Release(warm[i]);

            _registeredWith = NetworkManager.Singleton;
            if (_registeredWith != null) _registeredWith.PrefabHandler.AddHandler(_prefab.gameObject, this);
            else Debug.LogError("[PickupPool] NetworkManager가 없음");
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (_registeredWith != null) _registeredWith.PrefabHandler.RemoveHandler(_prefab.gameObject);
        }

        private Pickup Create()
        {
            Pickup p = Object.Instantiate(_prefab);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(p.gameObject, gameObject.scene);
            p.gameObject.SetActive(false);
            return p;
        }

        /// <summary>뭉치 하나를 꺼내 내용을 정하고 스폰. 실행: 서버.</summary>
        public Pickup ServerSpawn(int itemId, int count, Vector3 position, PlayerPlace place = PlayerPlace.OnPlanet)
        {
            Pickup p = _pool.Get();
            p.transform.SetPositionAndRotation(position, Quaternion.identity);
            p.ServerInit(itemId, count, place);
            p.NetworkObject.Spawn(destroyWithScene: false);
            return p;
        }

        // 클라: 서버가 스폰하면 NGO가 여기서 꺼내 간다
        public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
        {
            Pickup p = _pool.Get();
            p.transform.SetPositionAndRotation(position, rotation);
            return p.NetworkObject;
        }

        // 서버·클라: 디스폰되면 파괴 대신 풀로
        public void Destroy(NetworkObject networkObject)
        {
            if (networkObject.TryGetComponent(out Pickup p)) _pool.Release(p);
            else Object.Destroy(networkObject.gameObject);
        }
    }
}
