using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 왼쪽 위 내 초상화 (내 스킨). 체력은 같은 자리의 <see cref="PlayerHealthView"/>,
    /// 소지품은 가방 홀로그램(<see cref="BackpackHologramView"/>)이 맡는다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class PlayerStatusView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _portrait;
        [SerializeField] private SkinCatalog _skins;

        private PlayerSkin _skin;

        private void Awake()
        {
            _root.SetActive(false);
            PlayerAvatar.LocalPlayerSpawned += Bind;
            PlayerAvatar.LocalPlayerDespawned += Unbind;
        }

        // 이 HUD보다 내 플레이어가 먼저 생긴 경우
        private void Start()
        {
            PlayerAvatar mine = PlayerAvatar.FindLocal();
            if (_skin == null && mine != null) Bind(mine);
        }

        private void OnDestroy()
        {
            PlayerAvatar.LocalPlayerSpawned -= Bind;
            PlayerAvatar.LocalPlayerDespawned -= Unbind;
            Release();
        }

        private void Bind(PlayerAvatar avatar)
        {
            Release();
            _skin = avatar.GetComponent<PlayerSkin>();
            _skin.VisualChanged += HandleSkinChanged;
            _root.SetActive(true);
            ShowPortrait();
        }

        private void Unbind(PlayerAvatar avatar)
        {
            Release();
            _root.SetActive(false);
        }

        private void Release()
        {
            if (_skin != null) _skin.VisualChanged -= HandleSkinChanged;
            _skin = null;
        }

        private void HandleSkinChanged(GameObject visual) => ShowPortrait();

        // 스킨 번호는 스폰 직후에 올 수 있다 → 그때까지 비워 둔다
        private void ShowPortrait()
        {
            SkinData skin = _skins.Get(_skin.SkinIndex);
            _portrait.sprite = skin != null ? skin.Portrait : null;
            _portrait.enabled = _portrait.sprite != null;
        }
    }
}
