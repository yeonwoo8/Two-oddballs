using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 회복초 표시: 쓰면 줄어들어 새싹만 남고(다시 자랄 자리가 보인다), 다 자라면 커지며 돋아난다. 내가 쓸 수 있을 때만 "E" 안내.
    /// 모양은 <c>_plant</c>와 <c>_sprout</c> 아래에만 있어 모델을 바꿔 끼울 때 이 자식만 갈면 된다.
    /// 실행: 모두, 로컬 (판정과 무관).
    /// </summary>
    [RequireComponent(typeof(HealHerb))]
    public sealed class HealHerbView : MonoBehaviour
    {
        [Tooltip("자란 모양 (모델은 이 아래에)")]
        [SerializeField] private Transform _plant;
        [Tooltip("자라는 동안의 새싹")]
        [SerializeField] private Transform _sprout;
        [SerializeField] private TMP_Text _prompt;
        [Tooltip("사라지거나 돋아나는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _growDuration = 0.4f;

        private HealHerb _herb;
        private PlayerAvatar _local;
        private Camera _camera;
        private Vector3 _plantScale;
        private Vector3 _sproutScale;
        private float _grown = 1f;

        private void Awake()
        {
            _herb = GetComponent<HealHerb>();
            _plantScale = _plant.localScale;
            _sproutScale = _sprout.localScale;
            _sprout.gameObject.SetActive(false);
            _prompt.text = $"E  +{_herb.Settings.HealAmount}";
            _prompt.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!_herb.IsSpawned) return;
            UpdatePlant();
            UpdatePrompt();
        }

        private void UpdatePlant()
        {
            float target = _herb.IsGrown ? 1f : 0f;
            if (_grown == target) return;
            _grown = Mathf.MoveTowards(_grown, target, Time.deltaTime / _growDuration);
            Show(_plant, _plantScale, _grown);
            Show(_sprout, _sproutScale, 1f - _grown);
        }

        private static void Show(Transform model, Vector3 fullScale, float amount)
        {
            model.localScale = fullScale * Mathf.SmoothStep(0f, 1f, amount);
            bool visible = amount > 0f;
            if (model.gameObject.activeSelf != visible) model.gameObject.SetActive(visible);
        }

        private void UpdatePrompt()
        {
            if (_local == null) _local = PlayerAvatar.FindLocal();
            bool show = _local != null && _herb.CanUse(_local);
            if (_prompt.gameObject.activeSelf != show) _prompt.gameObject.SetActive(show);
            if (!show) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _prompt.transform.rotation = _camera.transform.rotation;
        }
    }
}
