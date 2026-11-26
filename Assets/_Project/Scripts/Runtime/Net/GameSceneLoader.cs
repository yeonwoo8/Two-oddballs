using System;
using System.Collections.Generic;
using Game.Level;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Net
{
    /// <summary>
    /// 세션 씬 로드. Bootstrap은 항상 남겨 두고(세션 메뉴·서비스 유지) 그 위에 additive로 올린다.
    ///   Ship  : 세션 동안 상주 (우주선 내부, 플레이어가 사는 곳)
    ///   행성  : 행성마다 교체, 활성 씬 (하늘·환경광)
    /// NGO는 씬 이벤트를 한 번에 하나만 처리하므로 Ship → 행성 순서로 이어서 로드한다.
    /// 실행: 로드는 서버(호스트), 정리는 모두 각자 로컬.
    /// </summary>
    public sealed class GameSceneLoader : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManager;
        [Tooltip("빌드 목록에 있는 우주선 내부 씬 이름")]
        [SerializeField] private string _shipSceneName = "Ship";
        [SerializeField] private PlanetData _startPlanet;

        private bool _isQuitting;

        /// <summary>서버: Ship 씬 로드가 모든 클라이언트에서 끝남. 플레이어 스폰 시점.</summary>
        public event Action<Scene> ShipLoaded;

        /// <summary>서버: Ship 씬이 로드되어 있는지.</summary>
        public bool IsShipLoaded => ShipScene.IsValid() && ShipScene.isLoaded;

        /// <summary>Ship 씬. 로드 전이면 유효하지 않다.</summary>
        public Scene ShipScene => SceneManager.GetSceneByName(_shipSceneName);

        private void Awake()
        {
            _networkManager.OnServerStarted += HandleServerStarted;
            _networkManager.OnClientStopped += HandleClientStopped;
        }

        private void OnDestroy()
        {
            if (_networkManager == null) return;
            _networkManager.OnServerStarted -= HandleServerStarted;
            _networkManager.OnClientStopped -= HandleClientStopped;
        }

        private void OnApplicationQuit() => _isQuitting = true;

        // 서버
        private void HandleServerStarted()
        {
            NetworkSceneManager sceneManager = _networkManager.SceneManager;

            // 기본(Single)이면 접속한 클라가 자기 씬을 전부 내리고 서버 활성 씬을 Single로 로드한다 → Bootstrap이 사라짐
            sceneManager.SetClientSynchronizationMode(LoadSceneMode.Additive);
            // 활성 씬(스카이박스·환경광)을 클라도 따라가게
            sceneManager.ActiveSceneSynchronizationEnabled = true;
            sceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;

            Load(_shipSceneName);
        }

        // 서버: 한 씬 로드가 모든 클라이언트에서 끝나면 다음 단계로
        private void HandleLoadEventCompleted(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
        {
            if (sceneName == _shipSceneName)
            {
                ShipLoaded?.Invoke(ShipScene);
                Load(_startPlanet.SceneName);
            }
            else if (sceneName == _startPlanet.SceneName)
            {
                _networkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
                SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
                Debug.Log($"[GameSceneLoader] Ship + {_startPlanet.DisplayName} 로드 완료 (server)");
            }
        }

        private void Load(string sceneName)
        {
            SceneEventProgressStatus status = _networkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
            if (status != SceneEventProgressStatus.Started)
                Debug.LogError($"[GameSceneLoader] '{sceneName}' 로드 실패: {status}");
        }

        // 모두: NGO는 끊겨도 씬을 내리지 않으므로 직접 정리
        private void HandleClientStopped(bool wasHost)
        {
            if (_isQuitting) return;

            Scene bootstrap = gameObject.scene;
            SceneManager.SetActiveScene(bootstrap);

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene != bootstrap && scene.isLoaded)
                    SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
