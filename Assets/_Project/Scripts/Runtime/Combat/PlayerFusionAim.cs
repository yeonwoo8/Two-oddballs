using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// 우클릭(누르고 있기) 융합 조준. 1단계: 내 화면에 조준선을 그리고, 조준 중에는 느려진다(<see cref="IMoveSpeedModifier"/>).
    /// 카메라 쪽(<see cref="AimCameraRig"/>)은 <see cref="IsAiming"/>을 읽어 시야를 민다.
    /// 다음 단계: 조준선을 동료에게 보내고(표시용 Unreliable), 서버가 발사 순간 교차를 판정.
    /// 실행: 소유자, 로컬.
    /// </summary>
    [RequireComponent(typeof(PlayerLocation), typeof(PlayerAim))]
    public sealed class PlayerFusionAim : NetworkBehaviour, IMoveSpeedModifier
    {
        [SerializeField] private FusionSettings _settings;
        [Tooltip("조준선 길이·높이에 쓴다 (사거리 = 탄속 × 수명)")]
        [SerializeField] private WeaponData _weapon;
        [Tooltip("융합 조준 버튼 (Player/FusionAim, 우클릭)")]
        [SerializeField] private InputActionReference _aimAction;
        [SerializeField] private LineRenderer _line;

        private PlayerLocation _location;
        private PlayerAim _aim;

        /// <summary>지금 조준 중인가 (행성 + 버튼 누름).</summary>
        public bool IsAiming { get; private set; }

        /// <summary>마지막으로 유효했던 조준 방향 (XZ 단위 벡터).</summary>
        public float2 AimDirection { get; private set; }

        public float SpeedMultiplier => IsAiming ? _settings.AimMoveMultiplier : 1f;

        private void Awake()
        {
            _location = GetComponent<PlayerLocation>();
            _aim = GetComponent<PlayerAim>();
            _line.useWorldSpace = true;
            _line.positionCount = 2;
            _line.widthMultiplier = _settings.AimLineWidth;
            _line.enabled = false;
            enabled = false; // 소유자만
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _aimAction.action.Enable();
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            enabled = false;
            IsAiming = false;
            _line.enabled = false;
        }

        private void Update()
        {
            bool aiming = _aimAction.action.IsPressed() && _location.Place == PlayerPlace.OnPlanet;
            bool hasDirection = _aim.TryGetDirection(out float2 direction);
            if (hasDirection) AimDirection = direction;
            IsAiming = aiming;

            _line.enabled = aiming && hasDirection;
            if (!_line.enabled) return;

            Vector3 p = transform.position;
            Vector3 dir = new Vector3(direction.x, 0f, direction.y);
            Vector3 start = new Vector3(p.x, p.y + _weapon.MuzzleHeight, p.z) + dir * _weapon.MuzzleDistance;
            _line.SetPosition(0, start);
            _line.SetPosition(1, start + dir * _weapon.Range);
        }
    }
}
