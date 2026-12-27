using UnityEngine;

namespace Game.Player
{
    /// <summary>회복하면 몸에서 초록 알갱이가 떠오른다 (동료 것도 보인다). 실행: 모두, 로컬.</summary>
    public sealed class HealFxView : MonoBehaviour
    {
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private ParticleSystem _particles;
        [SerializeField, Min(1)] private int _count = 14;

        private void OnEnable() => _health.Healed += HandleHealed;

        private void OnDisable() => _health.Healed -= HandleHealed;

        private void HandleHealed(int amount) => _particles.Emit(_count);
    }
}
