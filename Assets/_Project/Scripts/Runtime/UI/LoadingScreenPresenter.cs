using Game.Net;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 세션 단계, 네트워크 시작/정지, 내 캐릭터 준비를 모아 로딩 화면을 켜고 끈다 (<see cref="LoadingGate"/>).
    /// 이벤트로만 다시 계산하고 Update는 쓰지 않는다. 동기화 값은 없다.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class LoadingScreenPresenter : MonoBehaviour
    {
        [SerializeField] private LoadingScreenView _view;
        [SerializeField] private SessionMenuPresenter _sessionMenu;
        [SerializeField] private NetworkManager _networkManager;
        [Tooltip("캐릭터가 준비된 뒤 이만큼 더 덮어 둔다 (카메라가 자리 잡는 시간, 초)")]
        [SerializeField, Min(0f)] private float _settleSeconds = 0.3f;

        private bool _connecting;
        private bool _networkRunning;
        private bool _playerReady;
        private PlayerSkin _watchedSkin;

        private void OnEnable()
        {
            _networkManager.OnClientStarted += HandleNetworkStarted;
            _networkManager.OnClientStopped += HandleNetworkStopped;
            PlayerAvatar.LocalPlayerSpawned += HandleLocalSpawned;
            PlayerAvatar.LocalPlayerDespawned += HandleLocalDespawned;
        }

        // SessionMenuPresenter가 Awake에서 서비스를 만든 뒤에 구독한다
        private void Start()
        {
            _sessionMenu.Service.PhaseChanged += HandlePhaseChanged;
            _connecting = _sessionMenu.Service.Phase == SessionPhase.Connecting;
            _networkRunning = _networkManager.IsListening;
            Evaluate();
        }

        private void OnDisable()
        {
            if (_networkManager != null)
            {
                _networkManager.OnClientStarted -= HandleNetworkStarted;
                _networkManager.OnClientStopped -= HandleNetworkStopped;
            }
            PlayerAvatar.LocalPlayerSpawned -= HandleLocalSpawned;
            PlayerAvatar.LocalPlayerDespawned -= HandleLocalDespawned;
            if (_sessionMenu != null && _sessionMenu.Service != null) _sessionMenu.Service.PhaseChanged -= HandlePhaseChanged;
            UnwatchSkin();
        }

        private void HandlePhaseChanged(SessionPhase phase)
        {
            _connecting = phase == SessionPhase.Connecting;
            if (phase == SessionPhase.Failed) _view.HideImmediate(); // 실패하면 메뉴의 에러 문구가 바로 보여야 한다
            Evaluate();
        }

        private void HandleNetworkStarted()
        {
            _networkRunning = true;
            Evaluate();
        }

        private void HandleNetworkStopped(bool wasHost)
        {
            _networkRunning = false;
            _playerReady = false;
            UnwatchSkin();
            _view.HideImmediate();
            Evaluate();
        }

        // 내 캐릭터: 외형까지 붙어야 준비 완료 (외형이 없으면 빈 캡슐 자리만 보인다)
        private void HandleLocalSpawned(PlayerAvatar avatar)
        {
            UnwatchSkin();
            if (avatar.TryGetComponent(out PlayerSkin skin) && skin.Visual == null)
            {
                _watchedSkin = skin;
                _watchedSkin.VisualChanged += HandleVisualChanged;
                return;
            }
            _playerReady = true;
            Evaluate();
        }

        private void HandleVisualChanged(GameObject visual)
        {
            if (visual == null) return;
            UnwatchSkin();
            _playerReady = true;
            Evaluate();
        }

        private void HandleLocalDespawned(PlayerAvatar _)
        {
            _playerReady = false;
            UnwatchSkin();
            Evaluate();
        }

        private void UnwatchSkin()
        {
            if (_watchedSkin != null) _watchedSkin.VisualChanged -= HandleVisualChanged;
            _watchedSkin = null;
        }

        private void Evaluate()
        {
            if (LoadingGate.ShouldShow(_connecting, _networkRunning, _playerReady)) _view.Show();
            else _view.HideAfter(_settleSeconds);
        }
    }
}
