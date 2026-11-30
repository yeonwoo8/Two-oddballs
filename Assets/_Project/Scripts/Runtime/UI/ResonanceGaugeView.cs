using Game.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 공명 게이지 HUD (두 사람 공용). 막대 길이 = 값/최대, 가득 차면 색이 바뀌고 맥박친다 ("지금 융합 가능").
    /// 게이지(<see cref="ResonanceMeter"/>)는 Ship 씬과 함께 나중에 생기므로 생길 때 붙는다. 값이 바뀔 때만 갱신, 가득 찼을 때만 Update.
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class ResonanceGaugeView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [Tooltip("왼쪽 기준으로 늘어나는 막대 (앵커로 길이를 바꾼다)")]
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Image _fillImage;
        [SerializeField] private Color _chargingColor = new Color(0.85f, 0.8f, 1f, 1f);
        [SerializeField] private Color _fullColor = new Color(1f, 0.95f, 0.6f, 1f);

        private ResonanceMeter _meter;

        // 구독은 Awake/OnDestroy에서 한 번만: 아래에서 컴포넌트를 끄면 Start가 불리지 않는다.
        // enabled는 맥박 Update를 켜고 끄는 데만 쓴다.
        private void Awake()
        {
            _root.SetActive(false);
            enabled = false;
            ResonanceMeter.CurrentChanged += Bind;
            if (ResonanceMeter.Current != null) Bind(ResonanceMeter.Current);
        }

        private void OnDestroy()
        {
            ResonanceMeter.CurrentChanged -= Bind;
            if (_meter != null) _meter.ValueChanged -= HandleValueChanged;
        }

        private void Bind(ResonanceMeter meter)
        {
            if (_meter != null) _meter.ValueChanged -= HandleValueChanged;
            _meter = meter;
            _root.SetActive(meter != null);
            if (meter == null)
            {
                enabled = false;
                return;
            }
            meter.ValueChanged += HandleValueChanged;
            Refresh();
        }

        private void HandleValueChanged(int previous, int current) => Refresh();

        private void Refresh()
        {
            float ratio = _meter.Max > 0 ? Mathf.Clamp01((float)_meter.Value / _meter.Max) : 0f;
            _fill.anchorMax = new Vector2(ratio, 1f);
            bool full = _meter.IsFull;
            _fillImage.color = full ? _fullColor : _chargingColor;
            enabled = full; // 가득 찼을 때만 맥박
            if (!full) _fill.localScale = Vector3.one;
        }

        private void Update()
        {
            float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 10f);
            _fill.localScale = new Vector3(1f, pulse, 1f);
        }
    }
}
