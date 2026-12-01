using System;
using System.Collections;
using System.IO;
using Game.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
#if UNITY_EDITOR
using Unity.Multiplayer.PlayMode;
#endif

namespace Game.Net
{
    /// <summary>
    /// 에디터 전용 디버그 자동 시작. 플레이 모드에 들어가면 Multiplayer Play Mode 플레이어 태그를 보고
    /// 호스트 또는 클라이언트로 자동 접속한다.
    /// - Direct: Relay 없이 로컬 주소로 직접 붙는다 (빠름, 인터넷 불필요).
    /// - Relay: 호스트가 세션을 만들고 참가 코드를 공용 파일 + 클립보드에 올리면, 클라이언트가 읽어 코드로 참가한다
    ///   (실제 출시 경로와 같은 Sessions + Relay 흐름을 손 안 대고 확인).
    /// 실행: 각 에디터 인스턴스(메인 에디터, 가상 플레이어)가 자기 역할을 스스로 시작. 빌드에서는 아무것도 하지 않는다.
    /// </summary>
    public sealed class DebugAutoStart : MonoBehaviour
    {
        private enum Role { None, Host, Client }
        private enum Mode { Direct, Relay }

        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private UnityTransport _transport;

        [Tooltip("Direct: 127.0.0.1 직접 접속. Relay: 세션 만들기 → 참가 코드 자동 전달 → 코드로 참가.")]
        [SerializeField] private Mode _mode = Mode.Relay;

        [Header("Multiplayer Play Mode 태그 (Project Settings > Multiplayer > Playmode에 정의한 이름)")]
        [SerializeField] private string _hostTag = "Host";
        [SerializeField] private string _clientTag = "Client";

        [Tooltip("태그가 없는 메인 에디터의 역할. None이면 세션 메뉴가 뜬다. 로컬 자동 접속은 MPPM 창에서 메인 에디터에 Host 태그를 준다.")]
        [SerializeField] private Role _mainEditorFallback = Role.None;

        [Header("Direct 모드")]
        [SerializeField] private string _address = "127.0.0.1";
        [SerializeField] private ushort _port = 7777;

        [Header("Relay 모드")]
        [Tooltip("세션 서비스를 소유한 메뉴 Presenter. 버튼 대신 이것을 통해 만들기/참가해 메뉴 표시가 그대로 따라온다.")]
        [SerializeField] private SessionMenuPresenter _sessionMenu;
        [Tooltip("클라이언트가 호스트 코드를 기다리는 최대 시간(초).")]
        [SerializeField, Min(1f)] private float _clientWaitSeconds = 60f;
        [Tooltip("클라이언트가 우편함을 확인하는 간격(초).")]
        [SerializeField, Min(0.1f)] private float _pollIntervalSeconds = 0.5f;
        [Tooltip("클라이언트 시작 시각보다 이만큼(초) 앞서 쓰인 코드까지 받아준다. 호스트가 먼저 만들었을 때 대비.")]
        [SerializeField, Min(0f)] private float _acceptCodesOlderBySeconds = 30f;

#if UNITY_EDITOR
        private JoinCodeMailbox _mailbox;
        private SessionService _session;
        private bool _isRelayHost;

        private void Start()
        {
            Role role = ResolveRole();
            if (role == Role.None) return;

            if (_networkManager.IsListening)
            {
                Debug.LogWarning("[DebugAutoStart] 이미 네트워크가 시작되어 자동 시작을 건너뜀");
                return;
            }

            _networkManager.OnClientConnectedCallback += HandleClientConnected;

            if (_mode == Mode.Direct) StartDirect(role);
            else StartRelay(role);
        }

        private void OnDestroy()
        {
            if (_networkManager != null)
                _networkManager.OnClientConnectedCallback -= HandleClientConnected;

            if (_session != null) _session.PhaseChanged -= HandleHostPhaseChanged;

            // 호스트가 끝나면 코드도 무효 → 다음 실행의 클라이언트가 죽은 코드로 붙지 않게 지운다
            if (_isRelayHost) _mailbox?.Clear();
        }

        private void StartDirect(Role role)
        {
            _transport.SetConnectionData(_address, _port);
            bool started = role == Role.Host ? _networkManager.StartHost() : _networkManager.StartClient();
            Debug.Log($"[DebugAutoStart] Direct {role} 시작 {(started ? "성공" : "실패")} ({_address}:{_port})");
        }

        private void StartRelay(Role role)
        {
            if (_sessionMenu == null || _sessionMenu.Service == null)
            {
                Debug.LogError("[DebugAutoStart] Relay 모드에는 SessionMenuPresenter 연결이 필요함");
                return;
            }

            _session = _sessionMenu.Service;
            _mailbox = new JoinCodeMailbox(SharedMailboxPath());

            if (role == Role.Host)
            {
                _isRelayHost = true;
                _mailbox.Clear();
                _session.PhaseChanged += HandleHostPhaseChanged;
                Debug.Log("[DebugAutoStart] Relay Host: 세션 만드는 중");
                _ = _session.CreateAsync(); // 예외는 SessionService 안에서 Failed 단계로 바뀐다
            }
            else
            {
                Debug.Log($"[DebugAutoStart] Relay Client: 참가 코드 기다리는 중 ({_mailbox.FilePath})");
                StartCoroutine(ClientJoinLoop());
            }
        }

        private void HandleHostPhaseChanged(SessionPhase phase)
        {
            if (phase == SessionPhase.Failed)
            {
                Debug.LogWarning($"[DebugAutoStart] Relay Host 세션 만들기 실패: {_session.LastError}");
                return;
            }

            if (phase != SessionPhase.InSession || !_session.IsHost) return;

            string code = _session.Code;
            GUIUtility.systemCopyBuffer = code; // 다른 PC로 수동 참가할 때 바로 붙여넣기
            StartCoroutine(PublishCodeLoop(code));
        }

        // 우편함 게시는 실패할 수 있다(다른 인스턴스와 파일 경합) → 클라가 기다리는 동안 몇 번 더 시도한다
        private IEnumerator PublishCodeLoop(string code)
        {
            var wait = new WaitForSecondsRealtime(_pollIntervalSeconds);
            float deadline = Time.realtimeSinceStartup + _clientWaitSeconds;
            while (!_mailbox.Publish(code, DateTime.UtcNow))
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Debug.LogWarning($"[DebugAutoStart] 참가 코드 {code}를 우편함에 쓰지 못함 ({_mailbox.FilePath}). 클립보드로 수동 참가하세요.");
                    yield break;
                }
                Debug.LogWarning("[DebugAutoStart] 우편함 쓰기 실패, 다시 시도");
                yield return wait;
            }
            Debug.Log($"[DebugAutoStart] Relay Host 코드 {code} 전달 (우편함 + 클립보드)");
        }

        private IEnumerator ClientJoinLoop()
        {
            var wait = new WaitForSecondsRealtime(_pollIntervalSeconds);
            DateTime notBefore = DateTime.UtcNow.AddSeconds(-_acceptCodesOlderBySeconds);
            float deadline = Time.realtimeSinceStartup + _clientWaitSeconds;

            while (Time.realtimeSinceStartup < deadline)
            {
                SessionPhase phase = _session.Phase;
                if (phase == SessionPhase.InSession) yield break;

                bool canTry = phase == SessionPhase.Idle || phase == SessionPhase.Failed;
                if (canTry && _mailbox.TryRead(notBefore, out string code, out DateTime writtenAt))
                {
                    // 이 코드로 실패하면(지난 실행의 죽은 코드 등) 더 새로운 코드가 올라올 때까지 기다린다
                    notBefore = writtenAt;
                    Debug.Log($"[DebugAutoStart] Relay Client: 코드 {code}로 참가 시도");
                    _ = _session.JoinAsync(code);
                }

                yield return wait;
            }

            Debug.LogWarning($"[DebugAutoStart] Relay Client: {_clientWaitSeconds}초 안에 참가하지 못함. " +
                             "메인 에디터에 Host 태그가 있는지, 호스트 Console에 오류가 없는지 확인");
        }

        /// <summary>
        /// 메인 에디터와 가상 플레이어가 함께 보는 우편함 경로. 가상 플레이어는 &lt;루트&gt;/Library/VP/&lt;id&gt;/ 에서 돌므로
        /// 원본 프로젝트 루트로 되돌려 해시해, 같은 프로젝트끼리만 공유하고 다른 복제본과는 섞이지 않게 한다.
        /// </summary>
        private static string SharedMailboxPath()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath).Replace('\\', '/');
            int vp = projectRoot.IndexOf("/Library/VP/", StringComparison.OrdinalIgnoreCase);
            if (vp >= 0) projectRoot = projectRoot.Substring(0, vp);

            string fileName = "joincode-" + StableHash(projectRoot.ToLowerInvariant()).ToString("x8") + ".txt";
            return Path.Combine(Path.GetTempPath(), "TwoOddballs-MPPM", fileName);
        }

        // string.GetHashCode는 실행마다 달라질 수 있어 FNV-1a로 고정
        private static uint StableHash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619;
            }
            return hash;
        }

        private Role ResolveRole()
        {
            var tags = CurrentPlayer.Tags;
            for (int i = 0; i < tags.Count; i++)
            {
                if (tags[i] == _hostTag) return Role.Host;
                if (tags[i] == _clientTag) return Role.Client;
            }

            return CurrentPlayer.IsMainEditor ? _mainEditorFallback : Role.None;
        }

        private void HandleClientConnected(ulong clientId)
        {
            Debug.Log($"[DebugAutoStart] 접속: clientId={clientId}, IsHost={_networkManager.IsHost}, " +
                      $"IsServer={_networkManager.IsServer}, LocalClientId={_networkManager.LocalClientId}");
        }
#endif
    }
}
