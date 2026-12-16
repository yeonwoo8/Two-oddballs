using UnityEngine;

namespace Game.Player
{
    /// <summary>가방 표시등 색·경계와 가득 찼을 때 연출 수치. 두 캐릭터가 같이 쓴다.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Player/Backpack Settings", fileName = "BackpackSettings")]
    public sealed class BackpackSettings : ScriptableObject
    {
        [Header("경계 (%)")]
        [SerializeField, Range(1, 99)] private int _halfPercent = 50;
        [SerializeField, Range(1, 99)] private int _highPercent = 80;

        [Header("표시등")]
        [SerializeField] private Color _lowColor = new Color(0.45f, 1f, 0.75f);
        [SerializeField] private Color _halfColor = new Color(1f, 0.87f, 0.25f);
        [SerializeField] private Color _highColor = new Color(1f, 0.5f, 0.1f);
        [SerializeField] private Color _fullColor = new Color(1f, 0.15f, 0.15f);
        [Tooltip("주황일 때 깜빡이는 주기 (초)와 가장 어두울 때 밝기")]
        [SerializeField, Min(0.1f)] private float _blinkPeriod = 1.6f;
        [SerializeField, Range(0f, 1f)] private float _blinkMin = 0.2f;

        [Header("가득 참: 뚜껑·나사·증기")]
        [Tooltip("들썩이는 간격과 한 번의 길이 (초)")]
        [SerializeField, Min(0.1f)] private float _popInterval = 1.3f;
        [SerializeField, Min(0.05f)] private float _popDuration = 0.4f;
        [SerializeField] private float _lidHeight = 0.07f;
        [SerializeField] private float _lidTiltDegrees = 12f;
        [SerializeField] private float _screwDegrees = 25f;
        [SerializeField, Min(0)] private int _steamPerPop = 10;

        public float BlinkPeriod => _blinkPeriod;
        public float BlinkMin => _blinkMin;
        public float PopInterval => _popInterval;
        public float PopDuration => _popDuration;
        public float LidHeight => _lidHeight;
        public float LidTiltDegrees => _lidTiltDegrees;
        public float ScrewDegrees => _screwDegrees;
        public int SteamPerPop => _steamPerPop;

        /// <summary>찬 정도 (<see cref="BagRules"/>).</summary>
        public BagLevel Level(int count, int limit) => BagRules.Level(count, limit, _halfPercent, _highPercent);

        /// <summary>표시등 색 (깜빡임 전).</summary>
        public Color ColorOf(BagLevel level)
        {
            switch (level)
            {
                case BagLevel.Half: return _halfColor;
                case BagLevel.High: return _highColor;
                case BagLevel.Full: return _fullColor;
                default: return _lowColor;
            }
        }
    }
}
