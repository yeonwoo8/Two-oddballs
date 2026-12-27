using System.Text;
using Game.Net;
using Unity.Netcode;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 세션 메뉴 View와 <see cref="SessionService"/>를 잇는다. 서비스를 만들고 소유한다 (싱글톤 없음).
    /// 세션이 아닌 경로(DebugAutoStart)로 네트워크가 시작되면 메뉴를 숨긴다.
    /// 실행: 각 클라이언트 로컬.
    /// </summary>
    public sealed class SessionMenuPresenter : MonoBehaviour
    {
        [SerializeField] private SessionMenuView _view;
        [SerializeField] private SessionSettings _settings;
        [SerializeField] private NetworkManager _networkManager;

        private SessionService _service;

        /// <summary>
        /// 이 Presenter가 소유한 세션 서비스. 디버그 자동 접속(<see cref="DebugAutoStart"/>)이 버튼 대신 호출해
        /// 메뉴 표시(단계·코드)가 그대로 따라오게 한다. Awake 이후에 유효.
        /// </summary>
        public SessionService Service => _service;

        private void Awake()
        {
            _service = new SessionService(_settings, AuthProfile.ForThisInstance());
            _service.PhaseChanged += HandlePhaseChanged;
            _service.SignedIn += HandleSignedIn;

            _view.CreateClicked += HandleCreate;
            _view.JoinClicked += HandleJoin;
            _view.LeaveClicked += HandleLeave;
            _networkManager.OnClientStarted += HandleNetworkStarted;
        }

        private void Start()
        {
            Render();
            if (_networkManager.IsListening) HandleNetworkStarted();
        }

        private void OnDestroy()
        {
            _view.CreateClicked -= HandleCreate;
            _view.JoinClicked -= HandleJoin;
            _view.LeaveClicked -= HandleLeave;
            if (_networkManager != null) _networkManager.OnClientStarted -= HandleNetworkStarted;

            _service.PhaseChanged -= HandlePhaseChanged;
            _service.SignedIn -= HandleSignedIn;
            _service.Dispose();
        }

        // async void는 이벤트 핸들러에서만. 예외는 SessionService 안에서 잡아 상태로 바꾼다.
        private async void HandleCreate() => await _service.CreateAsync();
        private async void HandleJoin(string code) => await _service.JoinAsync(code);
        private async void HandleLeave() => await _service.LeaveAsync();

        // 호스트가 재접속한 사람을 알아보게 접속 요청에 Player ID를 싣는다 (GameSceneLoader의 승인이 읽는다)
        private void HandleSignedIn(string playerId) =>
            _networkManager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(playerId);

        private void HandlePhaseChanged(SessionPhase _) => Render();

        private void HandleNetworkStarted()
        {
            // 세션을 통하지 않은 시작 = 디버그 자동 시작. 세션 메뉴는 필요 없다.
            if (_service.Phase == SessionPhase.Idle) _view.SetVisible(false);
        }

        private void Render() => _view.Render(_service.Phase, _service.Code, _service.IsHost, _service.LastError);
    }
}
