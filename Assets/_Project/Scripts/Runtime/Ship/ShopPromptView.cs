using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>상점 앞에 오면 내 화면에만 "E Shop" 안내. 상점을 연 동안은 숨긴다. 실행: 모두, 로컬.</summary>
    [RequireComponent(typeof(ShipShop))]
    public sealed class ShopPromptView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _prompt;

        private ShipShop _shop;
        private PlayerAvatar _local;
        private Camera _camera;

        private void Awake()
        {
            _shop = GetComponent<ShipShop>();
            _prompt.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_local == null) _local = PlayerAvatar.FindLocal();
            bool show = _local != null && !PlayerShopper.LocalOpen && _shop.IsInReach(_local);
            if (_prompt.gameObject.activeSelf != show) _prompt.gameObject.SetActive(show);
            if (!show) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _prompt.transform.rotation = _camera.transform.rotation;
        }
    }
}
