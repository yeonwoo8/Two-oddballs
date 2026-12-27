using System;
using System.Collections;
using System.Collections.Generic;
using Game.Level;
using Game.Ship;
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
    /// 행성 이동(<see cref="PlanetTravel"/>이 부탁)은 옛 행성을 다 내린 뒤 새 행성을 올린다: 두 행성 모두 원점에 있어
    /// 겹치면 NavMesh·땅 높이·장애물이 섞인다.
    /// 접속과 씬 교체는 겹치지 않게 한다(<see cref="JoinGate"/>): 교체 중 온 접속은 승인을 기다리고, 들어오던 사람이 있으면 교체가 기다린다.
    /// 실행: 로드·접속 승인은 서버(호스트), 정리는 모두 각자 로컬.
    /// </summary>
    public sealed class GameSceneLoader : MonoBehaviour
    {
        [SerializeField] private NetworkManager _networkManager;
        [Tooltip("빌드 목록에 있는 우주선 내부 씬 이름")]
        [SerializeField] private string _shipSceneName = "Ship";
        [SerializeField] private PlanetData _startPlanet;

        private const float SceneEventRetrySeconds = 0.1f;

        [Tooltip("들어오는 중인 사람을 기다리는 최대 시간 (초). 넘으면 그 사람을 내보내고 행성 이동을 계속한다")]
        [SerializeField, Min(1f)] private float _joinWaitSeconds = 20f;

        private readonly JoinGate _gate = new JoinGate();
        // 서버: 씬 교체가 끝나길 기다리는 접속 (번호, 나중에 채울 답)
        private readonly List<(ulong Client, NetworkManager.ConnectionApprovalResponse Response)> _waitingJoins =
            new List<(ulong, NetworkManager.ConnectionApprovalResponse)>();

        private bool _isQuitting;
        private string _planetScene;        // 서버: 지금 올라가 있는 행성 씬
        private string _finishedSceneEvent; // 서버: 방금 모두에게서 끝난 씬 이벤트의 씬 이름 (이동 코루틴이 기다린다)
        private Coroutine _planetChange;

        /// <summary>서버: Ship 씬 로드가 모든 클라이언트에서 끝남. 플레이어 스폰 시점.</summary>
        public event Action<Scene> ShipLoaded;

        /// <summary>서버: 누가 접속을 요청함 (접속 번호, 함께 보낸 데이터). 승인 판단 전에 한 번.</summary>
        public event Action<ulong, byte[]> ServerApproving;

        /// <summary>서버: Ship 씬이 로드되어 있는지.</summary>
        public bool IsShipLoaded => ShipScene.IsValid() && ShipScene.isLoaded;

        /// <summary>Ship 씬. 로드 전이면 유효하지 않다.</summary>
        public Scene ShipScene => SceneManager.GetSceneByName(_shipSceneName);

        private void Awake()
        {
            _networkManager.OnServerStarted += HandleServerStarted;
            _networkManager.OnClientStopped += HandleClientStopped;
            _networkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            // 승인은 호스트·클라 설정이 같아야 접속된다 → 씬 값이 아니라 콜백과 함께 코드에서 켠다
            _networkManager.NetworkConfig.ConnectionApproval = true;
            _networkManager.ConnectionApprovalCallback = ApproveConnection;
        }

        private void OnDestroy()
        {
            if (_networkManager == null) return;
            _networkManager.OnServerStarted -= HandleServerStarted;
            _networkManager.OnClientStopped -= HandleClientStopped;
            _networkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            _networkManager.ConnectionApprovalCallback = null;
        }

        private void OnEnable() => PlanetTravel.ServerPlanetRequested += ServerChangePlanet;
        private void OnDisable() => PlanetTravel.ServerPlanetRequested -= ServerChangePlanet;

        private void OnApplicationQuit() => _isQuitting = true;

        // 서버: 씬을 바꾸는 중이면 답을 미룬다 (NGO가 매 프레임 다시 확인, 제한 시간은 ClientConnectionBufferTimeout)
        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false; // 플레이어는 PlayerSpawner가 만든다
            ulong clientId = request.ClientNetworkId;
            ServerApproving?.Invoke(clientId, request.Payload);
            if (clientId == NetworkManager.ServerClientId || _gate.TryAdmit(clientId))
            {
                response.Approved = true;
                return;
            }
            response.Pending = true;
            _waitingJoins.Add((clientId, response));
            Debug.Log($"[GameSceneLoader] client {clientId} 접속 대기 (씬 교체 중)");
        }

        // 서버: 씬 교체가 끝남 → 기다리던 접속을 받는다
        private void OpenGate()
        {
            _gate.EndSceneChange();
            foreach ((ulong client, NetworkManager.ConnectionApprovalResponse response) in _waitingJoins)
            {
                response.Approved = _gate.TryAdmit(client);
                response.Pending = false;
            }
            _waitingJoins.Clear();
        }

        // 서버: 씬을 다 받았다 / 끊겼다
        private void HandleSynchronizeComplete(ulong clientId) => _gate.Settle(clientId);

        private void HandleClientDisconnected(ulong clientId)
        {
            _gate.Settle(clientId);
            _waitingJoins.RemoveAll(w => w.Client == clientId);
        }

        // 서버
        private void HandleServerStarted()
        {
            _gate.BeginSceneChange(); // Ship과 첫 행성이 다 올라갈 때까지
            NetworkSceneManager sceneManager = _networkManager.SceneManager;

            // 기본(Single)이면 접속한 클라가 자기 씬을 전부 내리고 서버 활성 씬을 Single로 로드한다 → Bootstrap이 사라짐
            sceneManager.SetClientSynchronizationMode(LoadSceneMode.Additive);
            // 활성 씬(스카이박스·환경광)을 클라도 따라가게
            sceneManager.ActiveSceneSynchronizationEnabled = true;
            sceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
            sceneManager.OnSynchronizeComplete += HandleSynchronizeComplete;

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
                _planetScene = sceneName;
                SceneManager.SetActiveScene(SceneManager.GetSceneByName(sceneName));
                OpenGate();
                Debug.Log($"[GameSceneLoader] Ship + {_startPlanet.DisplayName} 로드 완료 (server)");
            }
        }

        private void Load(string sceneName)
        {
            SceneEventProgressStatus status = _networkManager.SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
            if (status != SceneEventProgressStatus.Started)
                Debug.LogError($"[GameSceneLoader] '{sceneName}' 로드 실패: {status}");
        }

        // 서버
        private void ServerChangePlanet(PlanetData next)
        {
            if (!_networkManager.IsServer || _planetChange != null) return;
            _planetChange = StartCoroutine(ChangePlanet(next));
        }

        // 서버: 활성 씬을 Ship으로 → 옛 행성 내리기 → 새 행성 올리기 → 활성 씬으로. 각 단계는 모든 클라이언트가 끝나야 넘어간다
        // (늦거나 끊긴 클라는 NGO가 제한 시간·끊김으로 정리하고 완료 이벤트를 준다).
        private IEnumerator ChangePlanet(PlanetData next)
        {
            NetworkSceneManager scenes = _networkManager.SceneManager;
            _gate.BeginSceneChange();
            yield return WaitForJoiners();
            scenes.OnLoadEventCompleted += HandlePlanetSceneEvent;
            scenes.OnUnloadEventCompleted += HandlePlanetSceneEvent;

            SceneManager.SetActiveScene(ShipScene); // 활성 씬은 내릴 수 없다. 탄·장애물도 이때 비워진다
            yield return RunSceneEvent(_planetScene, () => scenes.UnloadScene(SceneManager.GetSceneByName(_planetScene)));
            yield return RunSceneEvent(next.SceneName, () => scenes.LoadScene(next.SceneName, LoadSceneMode.Additive));

            scenes.OnLoadEventCompleted -= HandlePlanetSceneEvent;
            scenes.OnUnloadEventCompleted -= HandlePlanetSceneEvent;
            _planetScene = next.SceneName;
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(next.SceneName));
            _planetChange = null;
            OpenGate();
            Debug.Log($"[GameSceneLoader] {next.DisplayName} 도착 (server)");
            if (PlanetTravel.Current != null) PlanetTravel.Current.ServerPlanetReady();
        }

        // 서버: 이미 승인돼 씬을 받고 있는 사람이 끝나길 기다린다. 지금 행성을 내리면 그 사람은 내리라는 말을 이해하지 못하고 이동이 끝나지 않는다
        private IEnumerator WaitForJoiners()
        {
            float deadline = Time.realtimeSinceStartup + _joinWaitSeconds;
            while (_gate.IsAnyoneJoining)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    foreach (ulong clientId in new List<ulong>(_gate.Joining))
                    {
                        Debug.LogWarning($"[GameSceneLoader] client {clientId}가 {_joinWaitSeconds}초 안에 들어오지 못해 내보냄");
                        _gate.Settle(clientId);
                        _networkManager.DisconnectClient(clientId);
                    }
                    yield break;
                }
                yield return null;
            }
        }

        // 서버: 씬 이벤트 하나를 시작해 모두 끝날 때까지 기다린다. 다른 씬 이벤트가 진행 중이면 조금 뒤 다시 시도
        private IEnumerator RunSceneEvent(string sceneName, Func<SceneEventProgressStatus> start)
        {
            _finishedSceneEvent = null;
            SceneEventProgressStatus status = start();
            while (status == SceneEventProgressStatus.SceneEventInProgress)
            {
                yield return new WaitForSecondsRealtime(SceneEventRetrySeconds);
                status = start();
            }
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"[GameSceneLoader] '{sceneName}' 씬 이벤트 실패: {status}");
                yield break;
            }
            while (_finishedSceneEvent != sceneName) yield return null;
        }

        private void HandlePlanetSceneEvent(string sceneName, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut) =>
            _finishedSceneEvent = sceneName;

        // 모두: NGO는 끊겨도 씬을 내리지 않으므로 직접 정리
        private void HandleClientStopped(bool wasHost)
        {
            if (_isQuitting) return;
            if (_planetChange != null) StopCoroutine(_planetChange); // 이동 중에 세션이 끝남
            _planetChange = null;
            _gate.Reset();
            _waitingJoins.Clear();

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
