using Game.Combat;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 왼쪽 위 내 상태: 초상화(내 스킨)와 아날로그 골드 숫자판. 체력 막대는 같은 자리의 <see cref="PlayerHealthView"/>가 맡는다.
    /// 숫자판은 자리마다 0~9가 세로로 적힌 띠 하나를 UV로 밀어 굴린다 → 값이 바뀌어도 문자열을 만들지 않는다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class PlayerStatusView : MonoBehaviour
    {
        private const int DigitsOnStrip = 10;

        [SerializeField] private GameObject _root;

        [Header("초상화")]
        [SerializeField] private Image _portrait;
        [SerializeField] private SkinCatalog _skins;
        [Tooltip("내 스킨의 에너지 색으로 칠할 것들 (초상화·체력 틀)")]
        [SerializeField] private Graphic[] _skinTinted;

        [Header("골드 숫자판")]
        [SerializeField] private ItemData _gold;
        [Tooltip("자리별 바퀴. 0번 = 일의 자리. 텍스처는 아래에서 위로 0~9, 세로 반복")]
        [SerializeField] private RawImage[] _wheels;
        [Tooltip("창에 보이는 띠 높이 (숫자 칸 수). 1보다 크면 위아래 숫자가 살짝 보인다")]
        [SerializeField, Range(1f, 2f)] private float _windowDigits = 1.4f;
        [Tooltip("1초에 남은 차이의 몇 배를 좇나")]
        [SerializeField, Min(0.1f)] private float _rollCatchUp = 5f;
        [Tooltip("가장 느릴 때 초당 구르는 수")]
        [SerializeField, Min(0.1f)] private float _rollMinPerSecond = 5f;
        [Tooltip("골드가 도는 톱니 (굴러가는 동안 같이 돈다)")]
        [SerializeField] private RectTransform _gear;
        [SerializeField] private float _gearDegreesPerGold = 24f;

        private PlayerInventory _inventory;
        private PlayerSkin _skin;
        private int _goldId = -1;
        private int _target;
        private float _shown;

        private void Awake()
        {
            _root.SetActive(false);
            PlayerAvatar.LocalPlayerSpawned += Bind;
            PlayerAvatar.LocalPlayerDespawned += Unbind;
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
            _inventory = avatar.Inventory;
            _goldId = _inventory.Catalog.IdOf(_gold);
            _inventory.Changed += HandleInventoryChanged;
            _skin = avatar.GetComponent<PlayerSkin>();
            _skin.VisualChanged += HandleSkinChanged;

            _root.SetActive(true);
            ShowPortrait();
            HandleInventoryChanged();
            _shown = _target; // 처음에는 굴리지 않고 바로
            TurnWheels();
        }

        private void Unbind(PlayerAvatar avatar)
        {
            Release();
            _root.SetActive(false);
        }

        private void Release()
        {
            if (_inventory != null) _inventory.Changed -= HandleInventoryChanged;
            if (_skin != null) _skin.VisualChanged -= HandleSkinChanged;
            _inventory = null;
            _skin = null;
        }

        private void HandleInventoryChanged() => _target = OdometerRules.Clamp(_inventory.CountSynced(_goldId), _wheels.Length);

        private void HandleSkinChanged(GameObject visual) => ShowPortrait();

        // 스킨 번호는 스폰 직후에 올 수 있다 → 그때까지 비워 둔다
        private void ShowPortrait()
        {
            SkinData skin = _skins.Get(_skin.SkinIndex);
            _portrait.sprite = skin != null ? skin.Portrait : null;
            _portrait.enabled = _portrait.sprite != null;
            if (skin != null)
                foreach (Graphic g in _skinTinted) g.color = skin.EnergyColor;
        }

        private void Update()
        {
            if (_inventory == null)
            {
                // 이 HUD보다 내 플레이어가 먼저 생긴 경우
                PlayerAvatar mine = PlayerAvatar.FindLocal();
                if (mine == null) return;
                Bind(mine);
            }
            if (_shown == _target) return;
            float before = _shown;
            _shown = OdometerRules.Step(_shown, _target, _rollCatchUp, _rollMinPerSecond, Time.deltaTime);
            _gear.Rotate(0f, 0f, (before - _shown) * _gearDegreesPerGold);
            TurnWheels();
        }

        private void TurnWheels()
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                float center = OdometerRules.Wheel(_shown, i) + 0.5f; // 숫자 칸 가운데
                _wheels[i].uvRect = new Rect(0f, (center - _windowDigits * 0.5f) / DigitsOnStrip, 1f, _windowDigits / DigitsOnStrip);
            }
        }
    }
}
