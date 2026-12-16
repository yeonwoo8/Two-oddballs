using Game.Combat;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 광맥 안내: 캘 수 있는 광맥 위에 "E HOLD TO MINE", 캐는 동안 고리가 진행도만큼 찬다.
    /// 어느 광맥인지는 <see cref="PlayerMiner"/>가 고른다 → 안내가 뜬 광맥이 곧 E로 캐지는 광맥.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class MinePromptView : MonoBehaviour
    {
        [SerializeField] private RectTransform _root;
        [Tooltip("진행 고리 (Filled / Radial 360)")]
        [SerializeField] private Image _ringFill;
        [SerializeField] private GameObject _label;
        [Tooltip("광맥 바닥에서 안내까지 높이 (m)")]
        [SerializeField] private float _heightAboveVein = 2.2f;

        private PlayerAvatar _avatar;
        private PlayerMiner _miner;
        private Camera _camera;

        private void Awake() => _root.gameObject.SetActive(false);

        // 카메라가 움직인 뒤에 자리를 맞춘다
        private void LateUpdate()
        {
            if (_avatar == null)
            {
                _avatar = PlayerAvatar.FindLocal();
                _miner = _avatar != null ? _avatar.GetComponent<PlayerMiner>() : null;
            }
            if (_camera == null) _camera = Camera.main;

            Vein vein = FindVein();
            bool show = vein != null && _camera != null;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) return;

            Vector3 screen = _camera.WorldToScreenPoint(vein.transform.position + Vector3.up * _heightAboveVein);
            _root.position = new Vector3(screen.x, screen.y, 0f);
            _ringFill.fillAmount = vein.Progress;
            bool mining = _miner.IsMining;
            if (_label.activeSelf == mining) _label.SetActive(!mining); // 캐는 동안에는 고리만
        }

        private Vein FindVein()
        {
            if (_miner == null || _avatar.Location.Place != PlayerPlace.OnPlanet || _avatar.Health.IsDead) return null;
            return _miner.IsMining ? _miner.MiningVein : _miner.FindVeinInRange();
        }
    }
}
