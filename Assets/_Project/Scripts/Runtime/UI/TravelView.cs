using Game.Ship;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 행성 이동 화면: 카운트다운 숫자 + 초마다 흔들림 → 출발 직전부터 화면 덮기 → 도착하면 걷으며 행성 이름.
    /// 덮는 이유: 행성 씬을 바꾸는 동안 빛과 하늘이 잠깐 사라진다. 이동 중이거나 걷히는 중에만 Update를 켠다.
    /// 실행: 각자 로컬 (<see cref="PlanetTravel"/>의 단계를 읽기만 한다).
    /// </summary>
    public sealed class TravelView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _cover;
        [SerializeField] private TMP_Text _text;
        [Tooltip("초마다 흔들림 (카메라에 CinemachineImpulseListener). 비워 두면 없음")]
        [SerializeField] private CinemachineImpulseSource _shake;
        [Tooltip("마지막 1초의 흔들림 세기. 앞은 그보다 약하다")]
        [SerializeField, Min(0f)] private float _shakeForce = 0.5f;
        [Tooltip("출발 전 화면이 덮이기 시작하는 시간과, 도착 뒤 걷히는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 0.6f;
        [Tooltip("도착 뒤 행성 이름이 남는 시간 (초)")]
        [SerializeField, Min(0f)] private float _arrivedSeconds = 2f;

        private TravelPhase _phase;
        private int _shownSeconds = -1;
        private float _arrivedLeft;

        private void Awake()
        {
            Hide();
            PlanetTravel.PhaseChanged += HandlePhaseChanged;
        }

        private void OnDestroy() => PlanetTravel.PhaseChanged -= HandlePhaseChanged;

        private void HandlePhaseChanged(TravelPhase phase)
        {
            bool arrived = _phase == TravelPhase.Flying && phase == TravelPhase.Idle;
            _phase = phase;
            if (PlanetTravel.Current == null || (phase == TravelPhase.Idle && !arrived)) // 세션 끝 또는 평소
            {
                Hide();
                return;
            }

            _shownSeconds = -1;
            _text.gameObject.SetActive(true);
            enabled = true;
            if (phase == TravelPhase.Flying)
            {
                _cover.alpha = 1f;
                ShipEngine engine = ShipEngine.Current;
                _text.text = engine != null && engine.NextPlanet != null ? $"Flying to {engine.NextPlanet.DisplayName}..." : "Flying...";
            }
            else if (arrived)
            {
                _arrivedLeft = _arrivedSeconds;
                _text.text = "Arrived"; // 이름은 엔진 칸이 넘어온 뒤에 (아래 Update)
            }
        }

        private void Update()
        {
            PlanetTravel travel = PlanetTravel.Current;
            if (travel == null) return;
            switch (_phase)
            {
                case TravelPhase.Countdown:
                    _cover.alpha = 1f - Mathf.Clamp01(travel.TimeLeft / _fadeSeconds);
                    ShowCountdown(travel.SecondsLeft);
                    break;
                case TravelPhase.Idle:
                    UpdateArrived();
                    break;
            }
        }

        // 초가 바뀔 때만 글자를 만들고 한 번 흔든다
        private void ShowCountdown(int seconds)
        {
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _text.text = seconds > 0 ? $"Launching in {seconds}" : "Launch!";
            if (_shake != null) _shake.GenerateImpulseWithForce(_shakeForce / Mathf.Max(1, seconds));
        }

        private void UpdateArrived()
        {
            if (_shownSeconds < 0 && ShipEngine.Current != null && ShipEngine.Current.CurrentPlanet != null)
            {
                _shownSeconds = 0;
                _text.text = $"Arrived at {ShipEngine.Current.CurrentPlanet.DisplayName}";
            }
            _cover.alpha = Mathf.MoveTowards(_cover.alpha, 0f, Time.deltaTime / _fadeSeconds);
            _arrivedLeft -= Time.deltaTime;
            if (_arrivedLeft <= 0f && _cover.alpha <= 0f) Hide();
        }

        private void Hide()
        {
            _cover.alpha = 0f;
            _text.gameObject.SetActive(false);
            _shownSeconds = -1;
            enabled = false;
        }
    }
}
