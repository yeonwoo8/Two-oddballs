using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Game.Net
{
    /// <summary>
    /// Multiplayer Services 세션 만들기/참가/나가기. Relay 할당과 NetworkManager 시작은 SDK가 한다
    /// (<c>WithRelayNetwork</c>). 세션 종료는 반드시 <see cref="LeaveAsync"/>로 한다 (NetworkManager.Shutdown 직접 호출 금지).
    /// 실행: 각 클라이언트 로컬. 서버 판정 없음.
    /// </summary>
    public sealed class SessionService : IDisposable
    {
        private readonly SessionSettings _settings;
        private readonly string _authProfile;
        private readonly SessionFlow _flow = new SessionFlow();

        private ISession _session;
        private CancellationTokenSource _connectCts;

        /// <summary>단계가 바뀔 때. UI 갱신용.</summary>
        public event Action<SessionPhase> PhaseChanged;

        /// <summary>로그인됨 (Player ID). 네트워크가 시작되기 전에 온다 → 접속 요청에 실어 보낸다.</summary>
        public event Action<string> SignedIn;

        public SessionPhase Phase => _flow.Phase;
        public string LastError => _flow.LastError;
        /// <summary>현재 세션의 참가 코드. 세션이 없으면 null.</summary>
        public string Code => _session?.Code;
        public bool IsHost => _session != null && _session.IsHost;

        /// <param name="authProfile">인증 프로필. 같은 PC의 여러 인스턴스(MPPM)가 서로 다른 플레이어로 로그인하게 한다.</param>
        public SessionService(SessionSettings settings, string authProfile)
        {
            _settings = settings;
            _authProfile = authProfile;
            _flow.PhaseChanged += (_, next) => PhaseChanged?.Invoke(next);
        }

        /// <summary>세션을 만들고 호스트로 시작한다.</summary>
        public async Task CreateAsync()
        {
            if (!_flow.TryBeginConnect()) return;

            await ConnectAsync(async token =>
            {
                var options = new SessionOptions
                {
                    MaxPlayers = _settings.MaxPlayers,
                    IsPrivate = _settings.IsPrivate,
                }.WithRelayNetwork();

                return await MultiplayerService.Instance.CreateSessionAsync(options, token);
            });
        }

        /// <summary>참가 코드로 세션에 클라이언트로 들어간다. 코드 형식이 틀리면 바로 실패.</summary>
        public async Task JoinAsync(string rawCode)
        {
            if (!_flow.TryBeginConnect()) return;

            if (!JoinCode.TryNormalize(rawCode, out string code))
            {
                _flow.TryFailConnect($"Join code must be {JoinCode.Length} letters or digits.");
                return;
            }

            await ConnectAsync(async token =>
            {
                try
                {
                    return await MultiplayerService.Instance.JoinSessionByCodeAsync(code, new JoinSessionOptions(), token);
                }
                catch (SessionException e) when (e.Error == SessionError.SessionConflict)
                {
                    return await ReconnectAsync(code, token) ?? throw e;
                }
            });
        }

        // 튕긴 사람: 세션 서비스에는 아직 참가자로 남아 있어 참가가 거절된다 → 남아 있는 자리로 다시 연결한다
        private static async Task<ISession> ReconnectAsync(string code, CancellationToken token)
        {
            foreach (string id in await MultiplayerService.Instance.GetJoinedSessionIdsAsync())
            {
                ISession session = await MultiplayerService.Instance.ReconnectToSessionAsync(id, new ReconnectSessionOptions(), token);
                if (session.Code == code) return session;
                await session.LeaveAsync(); // 예전에 튕긴 다른 방
            }
            return null;
        }

        /// <summary>세션에서 나간다. 호스트가 나가면 세션이 닫힌다.</summary>
        public async Task LeaveAsync()
        {
            if (!_flow.TryBeginLeave()) return;

            ISession session = _session;
            try
            {
                await session.LeaveAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SessionService] Leave 중 예외 (무시하고 정리): {e.Message}");
            }

            Detach();
            _flow.MarkEnded();
        }

        public void Dispose()
        {
            _connectCts?.Cancel();
            if (_session != null)
            {
                ISession session = _session;
                Detach();
                _ = session.LeaveAsync(); // 앱 종료·씬 파괴 시 가능한 만큼만 정리
            }
        }

        private async Task ConnectAsync(Func<CancellationToken, Task<ISession>> connect)
        {
            _connectCts = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.ConnectTimeoutSeconds));
            try
            {
                await EnsureSignedInAsync();
                ISession session = await connect(_connectCts.Token);

                if (_flow.Phase != SessionPhase.Connecting)
                {
                    // 기다리는 사이 취소됨 → 늦게 들어온 세션은 바로 나간다
                    _ = session.LeaveAsync();
                    return;
                }

                Attach(session);
                _flow.TryCompleteConnect();
                Debug.Log($"[SessionService] {(session.IsHost ? "Created" : "Joined")} session code={session.Code}");
            }
            catch (OperationCanceledException)
            {
                _flow.TryFailConnect("Timed out.");
            }
            catch (SessionException e)
            {
                Debug.LogWarning($"[SessionService] {e.Error}: {e.Message}");
                _flow.TryFailConnect(e.Message);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                _flow.TryFailConnect(e.Message);
            }
            finally
            {
                _connectCts.Dispose();
                _connectCts = null;
            }
        }

        private async Task EnsureSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions().SetProfile(_authProfile);
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            SignedIn?.Invoke(AuthenticationService.Instance.PlayerId);
        }

        private void Attach(ISession session)
        {
            _session = session;
            _session.RemovedFromSession += HandleRemovedFromSession;
            _session.Deleted += HandleSessionDeleted;
        }

        private void Detach()
        {
            if (_session == null) return;
            _session.RemovedFromSession -= HandleRemovedFromSession;
            _session.Deleted -= HandleSessionDeleted;
            _session = null;
        }

        private void HandleRemovedFromSession()
        {
            // 내가 나가는 중이면 정상 종료, 아니면 끊김
            string reason = _flow.Phase == SessionPhase.Leaving ? null : "Disconnected from session.";
            Detach();
            _flow.MarkEnded(reason);
        }

        private void HandleSessionDeleted()
        {
            string reason = _flow.Phase == SessionPhase.Leaving ? null : "Host closed the session.";
            Detach();
            _flow.MarkEnded(reason);
        }
    }
}
