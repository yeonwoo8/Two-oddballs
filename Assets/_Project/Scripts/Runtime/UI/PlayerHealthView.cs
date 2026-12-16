using Game.Player;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 초상화를 감싸는 내 체력 호(6칸) + 맞을 때 화면 가장자리 빨간 번쩍임·흔들림 + 죽었을 때 부활 카운트다운.
    /// 체력은 <see cref="PlayerHealth"/>가 동기화한 서버 값을 읽기만 한다 (맞는 순간 = 서버가 깎은 순간).
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class PlayerHealthView : MonoBehaviour
    {
        [SerializeField] private GameObject _barRoot;
        [Tooltip("체력 호 조각들. 모두 같은 크기로 겹쳐 두고 Filled / Radial 360 / Origin Left / 반시계로 같은 만큼 채운다")]
        [SerializeField] private Image[] _arcSegments;
        [Tooltip("그림에서 호가 시작·끝나는 자리 (왼쪽에서 반시계로 잰 한 바퀴의 비율)")]
        [SerializeField, Range(0f, 1f)] private float _arcStart = 0.2f;
        [SerializeField, Range(0f, 1f)] private float _arcEnd = 0.54f;
        [Tooltip("이 비율 아래면 하트와 체력이 깜빡인다")]
        [SerializeField, Range(0f, 1f)] private float _lowRatio = 0.3f;
        [SerializeField] private Image _heart;
        [SerializeField] private Color _lowBlinkColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField, Min(0.1f)] private float _lowBlinkSpeed = 6f;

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
            if (!_barRoot.activeSelf) _barRoot.SetActive(true); // 초상화 옆에 늘 보인다 (우주선 안에서도)
            if (_deathRoot.activeSelf != dead) _deathRoot.SetActive(dead);

            float ratio = HealthBarRules.Fill(_health.Current, _health.Max);
            float arc = Mathf.Lerp(_arcStart, _arcEnd, ratio);
            bool low = ratio <= _lowRatio && !dead;
            Color tint = low ? Color.Lerp(Color.white, _lowBlinkColor, 0.5f - 0.5f * Mathf.Cos(Time.time * _lowBlinkSpeed)) : Color.white;
            for (int i = 0; i < _arcSegments.Length; i++)
            {
                _arcSegments[i].fillAmount = arc;
                _arcSegments[i].color = tint;
            }
            _heart.color = tint;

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
