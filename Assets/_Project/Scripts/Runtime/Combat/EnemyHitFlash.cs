using UnityEngine;

namespace Game.Combat
{
    /// <summary>체력이 줄면 잠깐 하얗게 깜빡인다. 연출이라 각자 로컬. 깜빡이는 동안만 Update.</summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyHitFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] _renderers;
        [Tooltip("번쩍일 때 기본색 배율. 팔레트 재질은 텍스처 × 기본색이라 1보다 커야 밝아진다")]
        [SerializeField, ColorUsage(false, true)] private Color _flashColor = new Color(2.5f, 2.5f, 2.5f, 1f);
        [SerializeField, Min(0.01f)] private float _duration = 0.1f;
        [Tooltip("예측 깜빡임 뒤 이 시간 안에 온 서버 체력 변화는 다시 깜빡이지 않는다 (같은 명중, 초)")]
        [SerializeField, Min(0f)] private float _confirmWindow = 0.5f;

        private Enemy _enemy;
        private MaterialPropertyBlock _block;
        private float _endTime;
        private float _lastPredictedTime = float.NegativeInfinity;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _block = new MaterialPropertyBlock();
            _enemy.HealthChanged += HandleHealthChanged;
            _enemy.PredictedHit += HandlePredictedHit;
            enabled = false;
        }

        private void OnDestroy()
        {
            _enemy.HealthChanged -= HandleHealthChanged;
            _enemy.PredictedHit -= HandlePredictedHit;
        }

        private void HandlePredictedHit()
        {
            _lastPredictedTime = Time.time;
            if (Time.time < _endTime) return; // 서버 체력이 먼저 와서 이미 깜빡이는 중
            Flash();
        }

        private void HandleHealthChanged(int previous, int current)
        {
            if (current >= previous) return;
            if (_enemy.IsConfirmedHitIncoming) return; // 그 탄이 닿을 때 깜빡인다
            if (Time.time - _lastPredictedTime < _confirmWindow) return; // 이미 예측으로 깜빡였다
            Flash();
        }

        private void Flash()
        {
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
