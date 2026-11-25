using UnityEngine;

namespace Game.Net
{
    /// <summary>세션(Sessions + Relay) 생성·참가 설정.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Net/Session Settings", fileName = "SessionSettings")]
    public sealed class SessionSettings : ScriptableObject
    {
        [SerializeField, Min(2)] private int _maxPlayers = 2;
        [Tooltip("true면 목록 검색에 안 나오고 참가 코드로만 들어온다.")]
        [SerializeField] private bool _isPrivate = true;
        [Tooltip("만들기/참가 요청이 이 시간 안에 끝나지 않으면 실패로 처리한다.")]
        [SerializeField, Min(1f)] private float _connectTimeoutSeconds = 15f;

        public int MaxPlayers => _maxPlayers;
        public bool IsPrivate => _isPrivate;
        public float ConnectTimeoutSeconds => _connectTimeoutSeconds;
    }
}
