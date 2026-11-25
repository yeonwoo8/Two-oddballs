using Game.Level;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Net
{
    /// <summary>
    /// 행성 씬 로드. Bootstrap은 항상 남겨 두고(세션 메뉴·서비스 유지) 행성 씬만 additive로 올리고 내린다.
    /// 실행: 로드는 서버(호스트), 정리는 모두 각자 로컬.
    /// - 서버 시작 → 클라 동기화 모드 Additive + 활성 씬 동기화 → 행성 씬 로드 → 활성 씬 지정
    /// - 네트워크 정지 → Bootstrap 외 씬을 로컬에서 내림 (NGO는 끊겨도 씬을 내리지 않는다)
    /// </summary>
    public sealed class GameSceneLoader : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private PlanetData _startPlanet;

        private bool _isQuitting;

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
            sceneManager.OnLoadComplete += HandleLoadComplete;

            SceneEventProgressStatus status = sceneManager.LoadScene(_startPlanet.SceneName, LoadSceneMode.Additive);
            if (status != SceneEventProgressStatus.Started)
                Debug.LogError($"[GameSceneLoader] '{_startPlanet.SceneName}' 로드 실패: {status}");
        }

        // 서버: 자기 쪽 로드가 끝나면 행성 씬을 활성 씬으로
        private void HandleLoadComplete(ulong clientId, string sceneName, LoadSceneMode mode)
        {
            if (clientId != _networkManager.LocalClientId || sceneName != _startPlanet.SceneName) return;

            _networkManager.SceneManager.OnLoadComplete -= HandleLoadComplete;
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
            Debug.Log($"[GameSceneLoader] {_startPlanet.DisplayName} 로드 완료 (server)");
        }

        // 모두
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
