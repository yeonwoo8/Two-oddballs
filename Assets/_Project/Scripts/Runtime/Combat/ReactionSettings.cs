using UnityEngine;

namespace Game.Combat
{
    /// <summary>두 색 반응과 공명 게이지 수치.</summary>
    [CreateAssetMenu(menuName = "Two Oddballs/Combat/Reaction Settings", fileName = "ReactionSettings")]
    public sealed class ReactionSettings : ScriptableObject
    {
        [Header("표식")]
        [Tooltip("맞은 적에 색 표식이 남는 시간 (초). 이 안에 다른 색이 맞히면 반응")]
        [SerializeField, Min(0.1f)] private float _markSeconds = 2f;
        [Tooltip("같은 적이 다시 반응하기까지 (초)")]
        [SerializeField, Min(0f)] private float _cooldownSeconds = 1.5f;

        [Header("반응 폭발")]
        [SerializeField, Min(0.1f)] private float _blastRadius = 2.5f;
        [SerializeField, Min(0)] private int _blastDamage = 30;
        [SerializeField] private Color _blastColor = new Color(1f, 0.95f, 0.7f, 1f);

        [Header("공명 게이지 (공용)")]
        [SerializeField, Min(1)] private int _gaugeMax = 100;
        [Tooltip("반응 1회당 충전량")]
        [SerializeField, Min(0)] private int _gaugePerReaction = 25;

        public ReactionParams ToParams() => new ReactionParams(_markSeconds, _cooldownSeconds);
        public float BlastRadius => _blastRadius;
        public int BlastDamage => _blastDamage;
        public Color BlastColor => _blastColor;
        public int GaugeMax => _gaugeMax;
        public int GaugePerReaction => _gaugePerReaction;
    }
}
