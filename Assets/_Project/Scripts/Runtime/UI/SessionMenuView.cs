using System;
using Game.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 세션 만들기/참가 메뉴 화면. 버튼·입력을 이벤트로 올리고, 받은 상태를 그리기만 한다 (로직 없음).
    /// 실행: 각 클라이언트 로컬.
    /// </summary>
    public sealed class SessionMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;

        [Header("Menu")]
        [SerializeField] private GameObject _menuPanel;
        [SerializeField] private Button _createButton;
        [SerializeField] private TMP_InputField _codeInput;
        [SerializeField] private Button _joinButton;

        [Header("In Session")]
        [SerializeField] private GameObject _inSessionPanel;
        [SerializeField] private TMP_Text _codeText;
        [SerializeField] private Button _copyButton;
        [SerializeField] private Button _leaveButton;

        [Header("Status")]
        [SerializeField] private TMP_Text _statusText;

        public event Action CreateClicked;
        public event Action<string> JoinClicked;
        public event Action LeaveClicked;

        private string _currentCode;

        private void Awake()
        {
            _createButton.onClick.AddListener(OnCreate);
            _joinButton.onClick.AddListener(OnJoin);
            _leaveButton.onClick.AddListener(OnLeave);
            _copyButton.onClick.AddListener(OnCopy);
        }

        private void OnDestroy()
        {
            _createButton.onClick.RemoveListener(OnCreate);
            _joinButton.onClick.RemoveListener(OnJoin);
            _leaveButton.onClick.RemoveListener(OnLeave);
            _copyButton.onClick.RemoveListener(OnCopy);
        }

        /// <summary>메뉴 전체 표시 여부.</summary>
        public void SetVisible(bool visible) => _root.SetActive(visible);

        /// <summary>현재 단계에 맞게 패널·버튼·문구를 갱신한다.</summary>
        public void Render(SessionPhase phase, string code, bool isHost, string error)
        {
            bool inSession = phase == SessionPhase.InSession || phase == SessionPhase.Leaving;
            bool canRequest = phase == SessionPhase.Idle || phase == SessionPhase.Failed;

            _menuPanel.SetActive(!inSession);
            _inSessionPanel.SetActive(inSession);

            _createButton.interactable = canRequest;
            _joinButton.interactable = canRequest;
            _codeInput.interactable = canRequest;
            _leaveButton.interactable = phase == SessionPhase.InSession;

            _currentCode = code;
            _codeText.text = string.IsNullOrEmpty(code) ? "-" : code;
            _statusText.text = StatusText(phase, isHost, error);
        }

        private static string StatusText(SessionPhase phase, bool isHost, string error)
        {
            switch (phase)
            {
                case SessionPhase.Connecting: return "Connecting...";
                case SessionPhase.InSession: return isHost ? "Hosting. Share the code." : "Joined.";
                case SessionPhase.Leaving: return "Leaving...";
                case SessionPhase.Failed: return "Failed: " + error;
                default: return "Create a session or enter a code.";
            }
        }

        private void OnCreate() => CreateClicked?.Invoke();
        private void OnJoin() => JoinClicked?.Invoke(_codeInput.text);
        private void OnLeave() => LeaveClicked?.Invoke();

        private void OnCopy()
        {
            if (!string.IsNullOrEmpty(_currentCode))
                GUIUtility.systemCopyBuffer = _currentCode;
        }
    }
}
