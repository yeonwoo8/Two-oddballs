using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 화면 전체를 덮는 로딩 오버레이. 켤 때는 즉시, 끌 때는 잠깐 기다렸다가 페이드아웃.
    /// 언제 켜고 끌지는 모른다 (<see cref="LoadingScreenPresenter"/>가 정함).
    /// 실행: 각자 로컬. 페이드 중에만 Update.
    /// </summary>
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [SerializeField] private GameObject _overlay;
        [SerializeField] private CanvasGroup _group;
        [SerializeField, Min(0.01f)] private float _fadeOutSeconds = 0.35f;

        private float _hideAt;

        /// <summary>오버레이가 보이는 중 (페이드아웃 중 포함).</summary>
        public bool IsVisible => _overlay.activeSelf;

        private void Awake()
        {
            _overlay.SetActive(false);
            enabled = false;
        }

        /// <summary>즉시 덮는다. 진행 중이던 페이드아웃은 취소.</summary>
        public void Show()
        {
            _overlay.SetActive(true);
            _group.alpha = 1f;
            _group.blocksRaycasts = true; // 로딩 중 뒤의 메뉴 버튼이 눌리지 않게
            enabled = false;
        }

        /// <summary>delay초 뒤 페이드아웃 (카메라가 자리를 잡을 시간).</summary>
        public void HideAfter(float delay)
        {
            if (!_overlay.activeSelf || enabled) return;
            _hideAt = Time.unscaledTime + delay;
            enabled = true;
        }

        /// <summary>즉시 숨긴다 (실패·나가기).</summary>
        public void HideImmediate()
        {
            _overlay.SetActive(false);
            enabled = false;
        }

        private void Update()
        {
            if (Time.unscaledTime < _hideAt) return;

            _group.alpha -= Time.unscaledDeltaTime / _fadeOutSeconds;
            _group.blocksRaycasts = false;
            if (_group.alpha > 0f) return;

            HideImmediate();
        }
    }
}
