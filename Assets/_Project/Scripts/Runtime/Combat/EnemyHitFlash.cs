using UnityEngine;

namespace Game.Combat
{
    /// <summary>체력이 줄면 잠깐 하얗게 깜빡인다. 연출이라 각자 로컬. 깜빡이는 동안만 Update.</summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyHitFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] _renderers;
        [SerializeField] private Color _flashColor = Color.white;
        [SerializeField, Min(0.01f)] private float _duration = 0.1f;

        private Enemy _enemy;
        private MaterialPropertyBlock _block;
        private float _endTime;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _block = new MaterialPropertyBlock();
            _enemy.HealthChanged += HandleHealthChanged;
            enabled = false;
        }

        private void OnDestroy() => _enemy.HealthChanged -= HandleHealthChanged;

        private void HandleHealthChanged(int previous, int current)
        {
            if (current >= previous) return;
            _block.SetColor(BaseColorId, _flashColor);
            Apply(_block);
            _endTime = Time.time + _duration;
            enabled = true;
        }

        private void Update()
        {
            if (Time.time < _endTime) return;
            Apply(null); // 원래 머티리얼 색으로
            enabled = false;
        }

        private void Apply(MaterialPropertyBlock block)
        {
            foreach (Renderer r in _renderers) r.SetPropertyBlock(block);
        }
    }
}
