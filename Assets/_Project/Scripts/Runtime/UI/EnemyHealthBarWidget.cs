using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>체력 바 하나 (배경 + 채움 + 위쪽 표식 증표). 값이 바뀔 때만 UI를 건드린다.</summary>
    public sealed class EnemyHealthBarWidget : MonoBehaviour
    {
        [Tooltip("왼쪽 기준으로 늘어나는 채움 (앵커로 길이를 바꾼다)")]
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Image _badge;

        private float _shownFill = -1f;
        private bool _badgeShown;
        private Color _badgeColor;

        public void SetFill(float ratio)
        {
            if (Mathf.Approximately(ratio, _shownFill)) return;
            _shownFill = ratio;
            _fill.anchorMax = new Vector2(ratio, 1f);
        }

        /// <summary>표식 색을 보여 준다. null이면 숨김.</summary>
        public void SetBadge(Color? color)
        {
            bool show = color.HasValue;
            if (show != _badgeShown)
            {
                _badgeShown = show;
                _badge.gameObject.SetActive(show);
            }
            if (show && color.Value != _badgeColor)
            {
                _badgeColor = color.Value;
                _badge.color = _badgeColor;
            }
        }
    }
}
