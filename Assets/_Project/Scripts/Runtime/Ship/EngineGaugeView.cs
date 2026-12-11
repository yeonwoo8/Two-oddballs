using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 엔진 게이지 → 보석 모양이 차오르는 표시(<see cref="GemEngineView"/>). 게이지가 바뀔 때만 갱신.
    /// 처음 붙을 때는 연출 없이 바로, 그 뒤로는 차오르는 연출.
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(ShipEngine), typeof(GemEngineView))]
    public sealed class EngineGaugeView : MonoBehaviour
    {
        private ShipEngine _engine;
        private GemEngineView _view;
        private bool _initialized;

        private void Awake()
        {
            _engine = GetComponent<ShipEngine>();
            _view = GetComponent<GemEngineView>();
            _engine.GaugeChanged += Refresh;
        }

        private void OnDestroy() => _engine.GaugeChanged -= Refresh;

        private void Start() => Refresh(); // 늦게 들어온 클라: 이미 찬 게이지를 바로 보여 준다

        private void Refresh()
        {
            if (!_engine.IsSpawned) return;
            int required = _engine.Required;
            int n = Mathf.Min(_view.Count, _engine.GaugeCount);
            for (int i = 0; i < n; i++)
                _view.SetFill(i, (float)_engine.GaugeOf(i) / required, instant: !_initialized);
            _initialized = n > 0;
        }
    }
}
