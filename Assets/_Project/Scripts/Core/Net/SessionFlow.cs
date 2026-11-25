using System;

namespace Game.Net
{
    /// <summary>세션 연결 단계.</summary>
    public enum SessionPhase
    {
        Idle,
        Connecting,
        InSession,
        Leaving,
        Failed,
    }

    /// <summary>
    /// 세션 연결 상태 머신. 허용된 전이만 통과시켜 중복 클릭, 연결 중 재요청,
    /// 이미 나간 뒤 도착한 비동기 결과 같은 꼬임을 막는다.
    /// 실행: 각 클라이언트 로컬 (세션 UI의 상태). 순수 C#.
    /// </summary>
    public sealed class SessionFlow
    {
        /// <summary>단계가 바뀔 때 (이전 단계, 새 단계).</summary>
        public event Action<SessionPhase, SessionPhase> PhaseChanged;

        public SessionPhase Phase { get; private set; } = SessionPhase.Idle;

        /// <summary>마지막 실패 사유. Failed 단계에서만 의미가 있다.</summary>
        public string LastError { get; private set; }

        /// <summary>만들기/참가 시작. Idle 또는 Failed에서만 가능.</summary>
        public bool TryBeginConnect()
        {
            if (Phase != SessionPhase.Idle && Phase != SessionPhase.Failed) return false;
            LastError = null;
            SetPhase(SessionPhase.Connecting);
            return true;
        }

        /// <summary>연결 성공. Connecting에서만 가능. false면 그 사이 취소된 것이므로 호출자가 정리해야 한다.</summary>
        public bool TryCompleteConnect()
        {
            if (Phase != SessionPhase.Connecting) return false;
            SetPhase(SessionPhase.InSession);
            return true;
        }

        /// <summary>연결 실패. Connecting에서만 가능.</summary>
        public bool TryFailConnect(string reason)
        {
            if (Phase != SessionPhase.Connecting) return false;
            LastError = reason;
            SetPhase(SessionPhase.Failed);
            return true;
        }

        /// <summary>나가기 시작. InSession에서만 가능.</summary>
        public bool TryBeginLeave()
        {
            if (Phase != SessionPhase.InSession) return false;
            SetPhase(SessionPhase.Leaving);
            return true;
        }

        /// <summary>
        /// 세션이 끝남 (스스로 나감, 호스트가 나감, 쫓겨남). reason이 있으면 Failed, 없으면 Idle.
        /// Idle·Failed에서는 아무것도 하지 않는다.
        /// </summary>
        public void MarkEnded(string reason = null)
        {
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.Failed) return;

            LastError = reason;
            SetPhase(reason == null ? SessionPhase.Idle : SessionPhase.Failed);
        }

        private void SetPhase(SessionPhase next)
        {
            SessionPhase previous = Phase;
            Phase = next;
            PhaseChanged?.Invoke(previous, next);
        }
    }
}
