using Game.Combat;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 내 과열 막대. 0~풀림 문턱(60) 흰색 → 그 위 주황 → 잠기면 빨갛게 깜빡. 풀림 문턱에 눈금을 둬
    /// "잠겼을 때 여기까지 식으면 다시 쏜다"가 보이게 한다. 열은 <see cref="PlayerShooter"/>가 시각으로 계산한 값을 읽기만 한다.
    /// 행성에 있을 때만 보인다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class HeatGaugeView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [Tooltip("왼쪽 기준으로 늘어나는 채움 (앵커로 길이를 바꾼다)")]
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Image _fillImage;
        [Tooltip("풀림 문턱(60) 눈금")]
        [SerializeField] private RectTransform _unlockMark;
        [SerializeField] private Color _coolColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color _hotColor = new Color(1f, 0.6f, 0.2f, 1f);
        [SerializeField] private Color _lockedColor = new Color(1f, 0.2f, 0.25f, 1f);

        private PlayerShooter _shooter;
        private PlayerLocation _location;
        private float _markRatio = -1f;

        // 구독은 Awake/OnDestroy에서. 이벤트를 놓쳤을 수도 있으니(이 HUD보다 내 플레이어가 먼저 생긴 경우)
        // 붙기 전에는 Update에서 내 플레이어를 직접 찾는다 → Update는 늘 켜 둔다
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
        }

        private void Bind(PlayerAvatar avatar)
        {
            _shooter = avatar.GetComponent<PlayerShooter>();
            _location = avatar.Location;
            _markRatio = -1f; // 수치는 PlayerShooter가 스폰될 때 정해지므로 그릴 때 맞춘다
            Debug.Log($"[HeatGauge] 내 플레이어(client {avatar.OwnerClientId})에 연결");
        }

        // 이벤트를 놓친 경우: 이미 스폰된 플레이어 중 내 것을 찾는다 (붙기 전까지만, 플레이어는 2명뿐)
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
            _shooter = null;
            _location = null;
            _root.SetActive(false);
        }

        private void Update()
        {
            if (_shooter == null && !TryBindExisting()) return;
            bool show = _location.Place == PlayerPlace.OnPlanet;
            if (_root.activeSelf != show) _root.SetActive(show);
            if (!show) return;

            HeatParams p = _shooter.HeatParams;
            if (p.Max <= 0f) return; // 아직 수치가 없음
            float mark = p.UnlockAt / p.Max;
            if (!Mathf.Approximately(mark, _markRatio))
            {
                _markRatio = mark;
                _unlockMark.anchorMin = new Vector2(mark, 0f);
                _unlockMark.anchorMax = new Vector2(mark, 1f);
            }

            float heat = _shooter.CurrentHeat;
            bool locked = _shooter.IsOverheated;
            float ratio = Mathf.Clamp01(heat / p.Max);
            _fill.anchorMax = new Vector2(ratio, 1f);

            if (locked)
            {
                bool blink = ((int)(Time.time * 8f) & 1) == 0;
                _fillImage.color = blink ? _lockedColor : _hotColor;
            }
            else
            {
                _fillImage.color = heat >= p.UnlockAt ? _hotColor : _coolColor;
            }
        }
    }
}
