using Game.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 내 체력 막대 + 맞을 때 화면 가장자리 빨간 번쩍임·흔들림 + 죽었을 때 부활 카운트다운.
    /// 체력은 <see cref="PlayerHealth"/>가 동기화한 서버 값을 읽기만 한다 (맞는 순간 = 서버가 깎은 순간).
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class PlayerHealthView : MonoBehaviour
    {
        [SerializeField] private GameObject _barRoot;
        [Tooltip("왼쪽 기준으로 늘어나는 채움 (앵커로 길이를 바꾼다)")]
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Image _fillImage;
        [SerializeField] private Color _healthyColor = new Color(0.55f, 1f, 0.7f, 0.95f);
        [SerializeField] private Color _lowColor = new Color(1f, 0.35f, 0.35f, 1f);
        [Tooltip("이 비율 아래면 낮은 체력 색")]
        [SerializeField, Range(0f, 1f)] private float _lowRatio = 0.3f;

        [Header("맞을 때")]
        [Tooltip("화면 가장자리 빨간 테 (가운데가 투명한 이미지)")]
        [SerializeField] private Image _vignette;
        [SerializeField, Min(0.01f)] private float _vignetteDuration = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _vignetteAlpha = 0.6f;
        [Tooltip("맞을 때 화면 흔들림 (카메라에 CinemachineImpulseListener). 비워 두면 없음")]
        [SerializeField] private Unity.Cinemachine.CinemachineImpulseSource _hitShake;
        [SerializeField, Min(0f)] private float _hitShakeForce = 0.4f;

        [Header("사망")]
        [SerializeField] private GameObject _deathRoot;
        [SerializeField] private TMP_Text _respawnText;

        private PlayerHealth _health;
        private PlayerLocation _location;
        private float _vignetteTimeLeft;
        private int _shownSeconds = -1;

        private void Awake()
        {
            _barRoot.SetActive(false);
            _deathRoot.SetActive(false);
            SetVignette(0f);
            PlayerAvatar.LocalPlayerSpawned += Bind;
            PlayerAvatar.LocalPlayerDespawned += Unbind;
        }

        private void OnDestroy()
        {
            PlayerAvatar.LocalPlayerSpawned -= Bind;
            PlayerAvatar.LocalPlayerDespawned -= Unbind;
            if (_health != null) _health.HealthChanged -= HandleHealthChanged;
        }

        private void Bind(PlayerAvatar avatar)
        {
            if (_health != null) _health.HealthChanged -= HandleHealthChanged;
            _health = avatar.Health;
            _location = avatar.Location;
            _health.HealthChanged += HandleHealthChanged;
        }

        // 이벤트를 놓친 경우(이 HUD보다 내 플레이어가 먼저 생김): 이미 스폰된 플레이어 중 내 것을 찾는다
        private bool TryBindExisting()
        {
            foreach (PlayerAvatar avatar in PlayerAvatar.All)
            {
                if (!avatar.IsOwner) continue;
                Bind(avatar);
                return true;
            }
            return false;
        }

        private void Unbind(PlayerAvatar avatar)
        {
            if (_health != null) _health.HealthChanged -= HandleHealthChanged;
            _health = null;
            _location = null;
            _barRoot.SetActive(false);
            _deathRoot.SetActive(false);
            SetVignette(0f);
        }

        private void HandleHealthChanged(int previous, int current)
        {
            if (current >= previous) return; // 회복·부활은 연출 없음
            _vignetteTimeLeft = _vignetteDuration;
            if (_hitShake != null) _hitShake.GenerateImpulseWithForce(_hitShakeForce);
        }

        private void Update()
        {
            if (_health == null && !TryBindExisting()) return;

            bool dead = _health.IsDead;
            bool showBar = !dead && _location.Place == PlayerPlace.OnPlanet;
            if (_barRoot.activeSelf != showBar) _barRoot.SetActive(showBar);
            if (_deathRoot.activeSelf != dead) _deathRoot.SetActive(dead);

            if (showBar)
            {
                float ratio = _health.Max > 0 ? Mathf.Clamp01((float)_health.Current / _health.Max) : 0f;
                _fill.anchorMax = new Vector2(ratio, 1f);
                _fillImage.color = ratio <= _lowRatio ? _lowColor : _healthyColor;
            }

            if (dead) UpdateRespawnText();
            else _shownSeconds = -1;

            if (_vignetteTimeLeft > 0f)
            {
                _vignetteTimeLeft -= Time.deltaTime;
                SetVignette(_vignetteAlpha * Mathf.Clamp01(_vignetteTimeLeft / _vignetteDuration));
            }
        }

        // 남은 초가 바뀔 때만 글자를 바꾼다 (매 프레임 문자열 할당 없음)
        private void UpdateRespawnText()
        {
            double left = _health.RespawnAt - NetworkManager.Singleton.ServerTime.Time;
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)left));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _respawnText.text = seconds > 0 ? $"Down! Ready to sortie in {seconds}" : "Ready";
        }

        private void SetVignette(float alpha)
        {
            Color c = _vignette.color;
            c.a = alpha;
            _vignette.color = c;
            _vignette.enabled = alpha > 0.001f;
        }
    }
}
