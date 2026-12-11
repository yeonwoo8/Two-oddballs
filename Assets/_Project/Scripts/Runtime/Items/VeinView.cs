using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 광맥 표시: 바닥 진행 링(서버와 같은 식으로 계산), 캐는 동안 결정 떨림, 범위 안이면 "Hold E" 안내,
    /// 완료되면 결정이 부풀었다 사라지고 그루터기만 남는다 (다시 생기면 결정이 돌아온다).
    /// 실행: 모두, 로컬 (판정과 무관).
    /// </summary>
    [RequireComponent(typeof(Vein))]
    public sealed class VeinView : MonoBehaviour
    {
        private const int RingSegments = 48;

        [SerializeField] private Transform _crystals;
        [Tooltip("다 캔 뒤 남는 그루터기 (없어도 됨)")]
        [SerializeField] private GameObject _depleted;
        [SerializeField] private LineRenderer _ring;
        [SerializeField] private float _ringRadius = 1.1f;
        [SerializeField] private float _ringHeight = 0.05f;
        [SerializeField] private TMP_Text _prompt;
        [Tooltip("캐는 동안 떨림 세기 (m)와 빠르기")]
        [SerializeField] private float _shakeAmount = 0.04f;
        [SerializeField] private float _shakeSpeed = 40f;
        [Tooltip("완료 때 부풀었다 사라지는 시간 (초)")]
        [SerializeField] private float _popDuration = 0.18f;

        private readonly Vector3[] _ringPoints = new Vector3[RingSegments + 1];
        private Vein _vein;
        private Vector3 _crystalsRest;
        private Vector3 _crystalsScale;
        private float _popStart = -1f;
        private PlayerAvatar _local;
        private Camera _camera;

        private void Awake()
        {
            _vein = GetComponent<Vein>();
            _crystalsRest = _crystals.localPosition;
            _crystalsScale = _crystals.localScale;
            _ring.useWorldSpace = false;
            _ring.positionCount = 0;
            _vein.Completed += HandleCompleted;
            if (_prompt != null) _prompt.gameObject.SetActive(false);
            if (_depleted != null) _depleted.SetActive(false);
        }

        private void OnDestroy() => _vein.Completed -= HandleCompleted;

        private void HandleCompleted() => _popStart = Time.time;

        private void Update()
        {
            if (!_vein.IsSpawned) return;
            bool completed = _vein.IsCompleted;

            UpdateCrystals(completed);
            UpdateRing(completed ? 0f : _vein.Progress);
            UpdatePrompt(completed);
        }

        private void UpdateCrystals(bool completed)
        {
            // 완료: 잠깐 부풀었다 사라진다
            if (_popStart >= 0f)
            {
                float t = (Time.time - _popStart) / _popDuration;
                if (t < 1f)
                {
                    _crystals.localScale = _crystalsScale * (1f + 0.35f * t);
                    return;
                }
                _popStart = -1f;
            }

            bool show = !completed;
            if (_crystals.gameObject.activeSelf != show)
            {
                _crystals.gameObject.SetActive(show);
                _crystals.localScale = _crystalsScale;
                if (_depleted != null) _depleted.SetActive(!show);
            }
            if (!show) return;

            // 캐는 동안 떨림
            if (_vein.MinerCount > 0)
            {
                float t = Time.time * _shakeSpeed;
                _crystals.localPosition = _crystalsRest + new Vector3(Mathf.Sin(t), 0f, Mathf.Cos(t * 1.3f)) * _shakeAmount;
            }
            else if (_crystals.localPosition != _crystalsRest)
            {
                _crystals.localPosition = _crystalsRest;
            }
        }

        // 바닥 링: 진행도만큼의 호 (미리 만든 배열, 할당 없음)
        private void UpdateRing(float progress)
        {
            int count = progress <= 0.001f ? 0 : Mathf.Max(2, Mathf.CeilToInt(progress * RingSegments) + 1);
            if (count == 0)
            {
                if (_ring.positionCount != 0) _ring.positionCount = 0;
                return;
            }
            float end = progress * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float a = end * i / (count - 1);
                _ringPoints[i] = new Vector3(Mathf.Sin(a) * _ringRadius, _ringHeight, Mathf.Cos(a) * _ringRadius);
            }
            _ring.positionCount = count;
            _ring.SetPositions(_ringPoints);
        }

        // "Hold E": 내 플레이어가 범위 안, 캐는 중이 아닐 때
        private void UpdatePrompt(bool completed)
        {
            if (_prompt == null) return;
            if (_local == null) _local = FindLocal();
            bool show = false;
            if (!completed && _local != null && _local.Location.Place == PlayerPlace.OnPlanet && !_local.Health.IsDead)
            {
                float r = _vein.Settings.Range;
                show = _vein.DistanceSqXZ(_local.transform.position) <= r * r && _vein.MinerCount == 0;
            }
            if (_prompt.gameObject.activeSelf != show) _prompt.gameObject.SetActive(show);
            if (!show) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _prompt.transform.rotation = _camera.transform.rotation; // 화면을 향하게
        }

        // 내 플레이어 (붙기 전까지만 찾는다, 플레이어는 2명뿐)
        private static PlayerAvatar FindLocal()
        {
            foreach (PlayerAvatar a in PlayerAvatar.All)
                if (a.IsOwner) return a;
            return null;
        }
    }
}
