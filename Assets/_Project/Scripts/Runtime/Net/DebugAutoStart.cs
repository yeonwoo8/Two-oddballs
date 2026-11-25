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
    /// 호스트 또는 클라이언트로 자동 접속한다. Relay 없이 로컬 주소로 직접 붙는다.
    /// 실행: 각 에디터 인스턴스(메인 에디터, 가상 플레이어)가 자기 역할을 스스로 시작. 빌드에서는 아무것도 하지 않는다.
    /// </summary>
    public sealed class DebugAutoStart : MonoBehaviour
    {
        private enum Role { None, Host, Client }

        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private UnityTransport _transport;

        [Header("Multiplayer Play Mode 태그 (Project Settings > Multiplayer > Playmode에 정의한 이름)")]
        [SerializeField] private string _hostTag = "Host";
        [SerializeField] private string _clientTag = "Client";

        [Tooltip("태그가 없는 메인 에디터의 역할. None이면 세션 메뉴가 뜬다. 로컬 자동 접속은 MPPM 창에서 메인 에디터에 Host 태그를 준다.")]
        [SerializeField] private Role _mainEditorFallback = Role.None;

        [Header("로컬 직접 접속")]
        [SerializeField] private string _address = "127.0.0.1";
        [SerializeField] private ushort _port = 7777;

#if UNITY_EDITOR
        private void Start()
        {
            Role role = ResolveRole();
            if (role == Role.None) return;

            if (_networkManager.IsListening)
            {
                Debug.LogWarning("[DebugAutoStart] 이미 네트워크가 시작되어 자동 시작을 건너뜀");
                return;
            }

            _transport.SetConnectionData(_address, _port);
            _networkManager.OnClientConnectedCallback += HandleClientConnected;

            bool started = role == Role.Host ? _networkManager.StartHost() : _networkManager.StartClient();
            Debug.Log($"[DebugAutoStart] {role} 시작 {(started ? "성공" : "실패")} ({_address}:{_port})");
        }

        private void OnDestroy()
        {
            if (_networkManager != null)
                _networkManager.OnClientConnectedCallback -= HandleClientConnected;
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
