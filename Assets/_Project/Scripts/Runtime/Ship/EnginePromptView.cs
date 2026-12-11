using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 엔진 앞에 오면 내 화면에만 "E Gem engine" 안내. 줌 중에는 숨긴다.
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(ShipEngine))]
    public sealed class EnginePromptView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _prompt;

        private ShipEngine _engine;
        private PlayerAvatar _local;
        private Camera _camera;

        private void Awake()
        {
            _engine = GetComponent<ShipEngine>();
            _prompt.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_local == null) _local = FindLocal();
            bool show = false;
            if (_local != null && _engine.IsSpawned && !PlayerEngineFeeder.LocalFocused
                && _local.Location.Place == PlayerPlace.InShip && !_local.Health.IsDead)
            {
                float r = _engine.Settings.Range;
                show = _engine.DistanceSqXZ(_local.transform.position) <= r * r;
            }
            if (_prompt.gameObject.activeSelf != show) _prompt.gameObject.SetActive(show);
            if (!show) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _prompt.transform.rotation = _camera.transform.rotation;
        }

        private static PlayerAvatar FindLocal()
        {
            var all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].IsOwner) return all[i];
            return null;
        }
    }
}
