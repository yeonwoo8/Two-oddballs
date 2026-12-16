using Game.Ship;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 등에 멘 가방의 겉모습: 찬 만큼 바뀌는 표시등, 가득 차면 들썩이는 뚜껑·흔들리는 나사·증기, 홀로그램 렌즈.
    /// 외형 프리팹(스킨)마다 하나. 개수는 이미 동기화돼 있어 따로 보내는 것이 없고, 동료 가방의 상태도 보인다.
    /// 실행: 모두, 로컬 (연출). 렌즈 점등은 내 화면에서만 (<see cref="SetProjector"/>).
    /// </summary>
    public sealed class BackpackGearView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private BackpackSettings _settings;
        [SerializeField] private Renderer[] _lights;
        [SerializeField] private Transform _lid;
        [SerializeField] private Transform[] _screws;
        [SerializeField] private ParticleSystem _steam;

        [Header("홀로그램 렌즈")]
        [SerializeField] private Renderer _lens;
        [SerializeField] private Color _lensOff = new Color(0.1f, 0.16f, 0.2f);
        [SerializeField] private Color _lensOn = new Color(0.6f, 1f, 1f);

        private MaterialPropertyBlock _block;
        private PlayerInventory _inventory;
        private Vector3 _lidRest;
        private Color _shownLight = Color.clear;
        private float _popStart;
        private float _tiltSign = 1f;
        private bool _wasFull;

        /// <summary>홀로그램이 나오는 자리.</summary>
        public Vector3 LensPosition => _lens.transform.position;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _inventory = GetComponentInParent<PlayerInventory>();
            _lidRest = _lid.localPosition;
            Paint(_lens, _lensOff);
        }

        /// <summary>렌즈를 켜고 끈다 (Tab). 실행: 각자 로컬.</summary>
        public void SetProjector(bool on) => Paint(_lens, on ? _lensOn : _lensOff);

        private void Update()
        {
            BagLevel level = ReadLevel();
            UpdateLight(level);
            UpdateRattle(level == BagLevel.Full);
        }

        private BagLevel ReadLevel()
        {
            ShipEngine engine = ShipEngine.Current;
            if (_inventory == null || !_inventory.IsSpawned || engine == null || !engine.IsSpawned) return BagLevel.Low;
            int gem = engine.CurrentGemId;
            return _settings.Level(_inventory.CountSynced(gem), _inventory.LimitOf(gem));
        }

        private void UpdateLight(BagLevel level)
        {
            Color color = _settings.ColorOf(level);
            if (level == BagLevel.High) color *= BagRules.Blink(Time.time, _settings.BlinkPeriod, _settings.BlinkMin);
            color.a = 1f;
            if (color == _shownLight) return;
            _shownLight = color;
            for (int i = 0; i < _lights.Length; i++) Paint(_lights[i], color);
        }

        private void UpdateRattle(bool full)
        {
            if (!full)
            {
                if (_wasFull) Pose(0f);
                _wasFull = false;
                return;
            }

            if (!_wasFull || Time.time - _popStart >= _settings.PopInterval)
            {
                _wasFull = true;
                _popStart = Time.time;
                _tiltSign = -_tiltSign; // 한 번은 왼쪽, 한 번은 오른쪽으로 기운다
                _steam.Emit(_settings.SteamPerPop);
            }
            Pose(BagRules.LidPop(Time.time - _popStart, _settings.PopDuration));
        }

        private void Pose(float pop)
        {
            _lid.localPosition = _lidRest + Vector3.up * (pop * _settings.LidHeight);
            _lid.localRotation = Quaternion.Euler(0f, 0f, pop * _tiltSign * _settings.LidTiltDegrees);
            for (int i = 0; i < _screws.Length; i++)
            {
                float angle = pop * _settings.ScrewDegrees * Mathf.Sin(Time.time * 60f + i * 2f);
                _screws[i].localRotation = Quaternion.Euler(angle, 0f, -angle);
            }
        }

        private void Paint(Renderer target, Color color)
        {
            _block.SetColor(BaseColorId, color);
            target.SetPropertyBlock(_block);
        }
    }
}
