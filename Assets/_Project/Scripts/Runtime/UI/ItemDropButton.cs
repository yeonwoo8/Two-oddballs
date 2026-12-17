using System;
using Game.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.UI
{
    /// <summary>
    /// 홀로그램의 아이템 줄·칸을 클릭하면 떨어뜨린다. 누르고 있으면 이어서 떨어진다. 커서를 올리면 테두리가 켜진다.
    /// 무엇을 떨어뜨릴지는 <see cref="BackpackHologramView"/>가 정해 주고, 요청도 거기서 보낸다.
    /// 컴포넌트를 끄면 커서 이벤트도 오지 않으므로 끄지 않고 상태로만 거른다.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class ItemDropButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const int None = -1;

        [SerializeField] private GameObject _highlight;
        [Tooltip("누르고 있을 때 두 번째가 떨어지기까지 (초)")]
        [SerializeField, Min(0f)] private float _firstDelay = 0.35f;
        [Tooltip("그다음부터의 간격 (초)")]
        [SerializeField, Min(0.02f)] private float _interval = 0.12f;

        private HoldRepeat _repeat;
        private bool _hovered;
        private int _pressedItem = None;

        /// <summary>떨어뜨릴 아이템 번호 (-1 = 빈 칸).</summary>
        public int ItemId { get; set; } = None;

        /// <summary>한 번 눌림 (아이템 번호).</summary>
        public event Action<int> Pressed;

        /// <summary>마우스를 누름(true) / 뗌(false). 패널이 닫혀도 뗄 때 온다.</summary>
        public event Action<bool> HeldChanged;

        private void Awake() => _highlight.SetActive(false);

        public void OnPointerEnter(PointerEventData eventData) => _hovered = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressedItem = None;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            _pressedItem = ItemId;
            HeldChanged?.Invoke(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            _pressedItem = None;
            HeldChanged?.Invoke(false);
        }

        private void Update()
        {
            bool lit = _hovered && ItemId != None;
            if (_highlight.activeSelf != lit) _highlight.SetActive(lit);

            // 누르기 시작한 그 아이템만: 다 떨어져 옆 칸이 당겨져 와도 이어서 버리지 않는다
            bool held = _pressedItem != None && _pressedItem == ItemId;
            if (_repeat.Step(held, Time.deltaTime, _firstDelay, _interval)) Pressed?.Invoke(_pressedItem);
        }
    }
}
