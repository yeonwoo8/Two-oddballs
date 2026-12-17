using Game.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>가방 홀로그램의 아이콘 칸 하나: 아이콘 + 개수, 쓸 수 있는 것이면 키 표시. 실행: 각자 로컬.</summary>
    public sealed class ItemSlotView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _count;
        [Tooltip("바로 쓰는 아이템(회복)에만 보이는 키")]
        [SerializeField] private GameObject _useKey;
        [SerializeField, Range(0f, 1f)] private float _emptyAlpha = 0.35f;
        [SerializeField] private ItemDropButton _drop;

        /// <summary>클릭해서 떨어뜨리기.</summary>
        public ItemDropButton Drop => _drop;

        /// <summary>내용을 바꾼다 (item이 null이면 빈 칸).</summary>
        public void Show(int itemId, ItemData item, int count)
        {
            _drop.ItemId = item != null ? itemId : -1;
            bool filled = item != null;
            _group.alpha = filled ? 1f : _emptyAlpha;
            _icon.enabled = filled;
            _count.enabled = filled;
            _useKey.SetActive(filled && item.HealAmount > 0);
            if (!filled) return;
            _icon.sprite = item.Icon;
            _icon.color = item.Icon != null ? Color.white : item.Color; // 아이콘이 없으면 색으로
            _count.SetText("{0}", count);
        }
    }
}
