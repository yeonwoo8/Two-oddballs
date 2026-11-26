using System.Collections.Generic;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Net
{
    /// <summary>
    /// 플레이어를 우주선 안 빈 <see cref="SpawnPoint"/>에 스폰한다. NetworkManager의 자동 플레이어 스폰은 쓰지 않는다
    /// (Ship 씬이 로드된 뒤, 정해진 위치에 스폰해야 하므로).
    /// 스폰한 플레이어는 Ship 씬으로 옮겨 행성 씬이 바뀌어도 사라지지 않게 한다.
    /// 스킨은 접속 순서대로(<see cref="SkinAssigner"/>) 스폰 직전에 정해, 첫 동기화 값으로 함께 보낸다.
    /// 실행: 서버.
    /// </summary>
    public sealed class PlayerSpawner : MonoBehaviour
    {
        private const float OccupiedRadius = 1f;

        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private GameSceneLoader _sceneLoader;
        [SerializeField] private NetworkObject _playerPrefab;
        [SerializeField] private SkinCatalog _skinCatalog;

        private readonly List<float3> _pointPositions = new List<float3>();
        private readonly List<float3> _occupants = new List<float3>();
        private readonly List<int> _usedSkins = new List<int>();

        private void Awake()
        {
            _networkManager.OnServerStarted += HandleServerStarted;
            _sceneLoader.ShipLoaded += HandleShipLoaded;
        }

        private void OnDestroy()
        {
            if (_sceneLoader != null) _sceneLoader.ShipLoaded -= HandleShipLoaded;
            if (_networkManager == null) return;
            _networkManager.OnServerStarted -= HandleServerStarted;
            if (_networkManager.SceneManager != null)
                _networkManager.SceneManager.OnSynchronizeComplete -= HandleSynchronizeComplete;
        }

        private void HandleServerStarted()
        {
            // 나중에 들어온 클라: 씬 동기화가 끝난 뒤 스폰
            _networkManager.SceneManager.OnSynchronizeComplete += HandleSynchronizeComplete;
        }

        // 호스트(와 그 전에 붙은 클라): Ship 로드가 끝나면 아직 플레이어가 없는 모두를 스폰
        private void HandleShipLoaded(Scene shipScene)
        {
            foreach (ulong clientId in _networkManager.ConnectedClientsIds)
                TrySpawn(clientId, shipScene);
        }

        private void HandleSynchronizeComplete(ulong clientId)
        {
            if (_sceneLoader.IsShipLoaded) TrySpawn(clientId, _sceneLoader.ShipScene);
        }

        private void TrySpawn(ulong clientId, Scene shipScene)
        {
            NetworkClient client = _networkManager.ConnectedClients[clientId];
            if (client.PlayerObject != null) return;

            SpawnPoint point = PickFreePoint(shipScene);
            if (point == null)
            {
                Debug.LogError("[PlayerSpawner] Ship 씬에 SpawnPoint가 없음");
                return;
            }

            NetworkObject player = Instantiate(_playerPrefab, point.transform.position, point.transform.rotation);
            int skin = AssignSkin(player);
            player.SpawnAsPlayerObject(clientId, destroyWithScene: false);
            // 행성 씬(활성 씬)에 생기므로 상주하는 Ship 씬으로 옮긴다. 클라도 따라 옮겨진다 (SceneMigrationSynchronization).
            SceneManager.MoveGameObjectToScene(player.gameObject, shipScene);

            Debug.Log($"[PlayerSpawner] client {clientId} → {point.name}, skin {skin}");
        }

        private int AssignSkin(NetworkObject player)
        {
            if (!player.TryGetComponent(out PlayerSkin skin)) return PlayerSkin.Unassigned;

            _usedSkins.Clear();
            foreach (NetworkClient c in _networkManager.ConnectedClientsList)
                if (c.PlayerObject != null && c.PlayerObject.TryGetComponent(out PlayerSkin other))
                    _usedSkins.Add(other.SkinIndex);

            int index = SkinAssigner.PickIndex(_usedSkins, _skinCatalog.Count);
            skin.ServerAssign(index);
            return index;
        }

        private SpawnPoint PickFreePoint(Scene shipScene)
        {
            var points = new List<SpawnPoint>();
            foreach (GameObject root in shipScene.GetRootGameObjects())
                points.AddRange(root.GetComponentsInChildren<SpawnPoint>());

            _pointPositions.Clear();
            foreach (SpawnPoint p in points) _pointPositions.Add(p.transform.position);

            _occupants.Clear();
            foreach (NetworkClient c in _networkManager.ConnectedClientsList)
                if (c.PlayerObject != null) _occupants.Add(c.PlayerObject.transform.position);

            int index = SpawnPointPicker.PickIndex(_pointPositions, _occupants, OccupiedRadius);
            return index >= 0 ? points[index] : null;
        }
    }
}
