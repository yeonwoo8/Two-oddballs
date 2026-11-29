using Game.Combat;
using Unity.Cinemachine;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 우클릭 조준 중 쿼터뷰 카메라를 조준 방향으로 밀고(look-ahead) 다가가게(줌 인) 한다 (<see cref="AimCamera"/>).
    /// 줌 인으로 "노려 쏜다"는 집중감을 주고, 좁아진 시야는 조준 방향으로 미는 것으로 일부 메운다.
    /// 카메라는 각자 화면의 일이라 네트워크 비용이 없다.
    /// 실행: 각자 로컬. 조준 중이거나 돌아오는 중에만 값을 바꾼다.
    /// </summary>
    [RequireComponent(typeof(CinemachineFollow))]
    public sealed class AimCameraRig : MonoBehaviour
    {
        private const float SettleEpsilon = 1e-3f;

        [SerializeField] private FusionSettings _settings;

        private CinemachineFollow _follow;
        private Vector3 _baseOffset;
        private PlayerFusionAim _aim;
        private float2 _lookAhead;
        private float _zoom = 1f;

        private void Awake()
        {
            _follow = GetComponent<CinemachineFollow>();
            _baseOffset = _follow.FollowOffset;
        }

        private void OnEnable()
        {
            PlayerAvatar.LocalPlayerSpawned += HandleSpawned;
            PlayerAvatar.LocalPlayerDespawned += HandleDespawned;
        }

        private void OnDisable()
        {
            PlayerAvatar.LocalPlayerSpawned -= HandleSpawned;
            PlayerAvatar.LocalPlayerDespawned -= HandleDespawned;
        }

        private void HandleSpawned(PlayerAvatar avatar) => _aim = avatar.GetComponent<PlayerFusionAim>();

        private void HandleDespawned(PlayerAvatar avatar)
        {
            if (_aim != null && _aim.gameObject == avatar.gameObject) _aim = null;
        }

        private void Update()
        {
            bool aiming = _aim != null && _aim.IsAiming;

            // 다 돌아와 있으면 아무것도 안 한다
            if (!aiming && math.lengthsq(_lookAhead) < SettleEpsilon && math.abs(_zoom - 1f) < SettleEpsilon)
            {
                if (_follow.FollowOffset != _baseOffset) _follow.FollowOffset = _baseOffset;
                _lookAhead = float2.zero;
                _zoom = 1f;
                return;
            }

            float2 lookTarget = AimCamera.TargetLookAhead(aiming, aiming ? _aim.AimDirection : float2.zero, _settings.LookAheadDistance);
            float zoomTarget = AimCamera.TargetZoom(aiming, _settings.ZoomScale);

            float dt = Time.deltaTime;
            _lookAhead = AimCamera.Damp(_lookAhead, lookTarget, _settings.CameraSharpness, dt);
            _zoom = AimCamera.Damp(_zoom, zoomTarget, _settings.CameraSharpness, dt);
            _follow.FollowOffset = _baseOffset * _zoom + new Vector3(_lookAhead.x, 0f, _lookAhead.y);
        }
    }
}
