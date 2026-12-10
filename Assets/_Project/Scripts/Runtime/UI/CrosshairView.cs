using Game.Combat;
using Game.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// 행성에서 OS 커서 대신 보이는 조준점 + 히트 마커.
    ///   조준점: 커서를 따라간다. 몬스터 몸통 위면 흰 테두리가 조금 커지고, 머리 위면 빨갛게 커진다 ("지금 쏘면 헤드샷").
    ///   히트 마커: 내 탄이 맞으면 X가 번쩍, 헤드샷이면 더 크고 빨갛게. 내 화면 시뮬레이션의 명중으로 바로 띄운다
    ///   (클라는 예측, 피해는 서버가 정한다).
    /// 우주선 안이나 UI 위에서는 OS 커서를 다시 보인다.
    /// 실행: 각자 로컬 (내 플레이어).
    /// </summary>
    public sealed class CrosshairView : MonoBehaviour
    {
        [SerializeField] private RectTransform _root;
        [SerializeField] private Image _reticle;
        [SerializeField] private RectTransform _hitMarker;
        [SerializeField] private Image _hitMarkerImage;

        [Header("조준점")]
        [SerializeField] private Color _idleColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color _bodyColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private Color _headColor = new Color(1f, 0.25f, 0.25f, 1f);
        [SerializeField, Min(0.1f)] private float _bodyScale = 1.2f;
        [SerializeField, Min(0.1f)] private float _headScale = 1.5f;

        [Header("히트 마커")]
        [SerializeField, Min(0.01f)] private float _hitDuration = 0.18f;
        [SerializeField] private Color _hitColor = Color.white;
        [SerializeField] private Color _headshotHitColor = new Color(1f, 0.2f, 0.2f, 1f);
        [SerializeField, Min(0.1f)] private float _headshotHitScale = 1.6f;

        private PlayerAim _aim;
        private PlayerLocation _location;
        private ulong _localClientId;
        private float _hitTimeLeft;
        private bool _hitWasHeadshot;
        private bool _cursorHidden;

        private void Awake()
        {
            _root.gameObject.SetActive(false);
            _hitMarker.gameObject.SetActive(false);
            PlayerAvatar.LocalPlayerSpawned += Bind;
            PlayerAvatar.LocalPlayerDespawned += Unbind;
            BoltRequests.HitSimulated += HandleHit;
        }

        private void OnDestroy()
        {
            PlayerAvatar.LocalPlayerSpawned -= Bind;
            PlayerAvatar.LocalPlayerDespawned -= Unbind;
            BoltRequests.HitSimulated -= HandleHit;
            SetCursorHidden(false);
        }

        private void Bind(PlayerAvatar avatar)
        {
            _aim = avatar.GetComponent<PlayerAim>();
            _location = avatar.Location;
            _localClientId = avatar.OwnerClientId;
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
            _aim = null;
            _location = null;
            _root.gameObject.SetActive(false);
            SetCursorHidden(false);
        }

        private void HandleHit(BoltHit hit)
        {
            if (_aim == null || hit.Shooter != _localClientId) return; // 내 탄만
            _hitTimeLeft = _hitDuration;
            _hitWasHeadshot = hit.Headshot;
        }

        private void Update()
        {
            if (_aim == null && !TryBindExisting()) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool show = _location.Place == PlayerPlace.OnPlanet && !overUi;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            SetCursorHidden(show);
            if (!show) return;

            _root.position = _aim.PointerScreenPosition; // Screen Space Overlay: 화면 좌표 그대로

            AimZone zone = _aim.HoverZone;
            _reticle.color = zone == AimZone.Head ? _headColor : zone == AimZone.Body ? _bodyColor : _idleColor;
            float scale = zone == AimZone.Head ? _headScale : zone == AimZone.Body ? _bodyScale : 1f;
            _reticle.rectTransform.localScale = new Vector3(scale, scale, 1f);

            UpdateHitMarker();
        }

        private void UpdateHitMarker()
        {
            bool visible = _hitTimeLeft > 0f;
            if (_hitMarker.gameObject.activeSelf != visible) _hitMarker.gameObject.SetActive(visible);
            if (!visible) return;

            _hitTimeLeft -= Time.deltaTime;
            float t = Mathf.Clamp01(_hitTimeLeft / _hitDuration); // 1 → 0
            Color c = _hitWasHeadshot ? _headshotHitColor : _hitColor;
            c.a *= t;
            _hitMarkerImage.color = c;
            float baseScale = _hitWasHeadshot ? _headshotHitScale : 1f;
            float s = baseScale * (1f + 0.3f * t); // 크게 떴다가 줄어든다
            _hitMarker.localScale = new Vector3(s, s, 1f);
        }

        private void SetCursorHidden(bool hidden)
        {
            if (_cursorHidden == hidden) return;
            _cursorHidden = hidden;
            Cursor.visible = !hidden;
        }
    }
}
