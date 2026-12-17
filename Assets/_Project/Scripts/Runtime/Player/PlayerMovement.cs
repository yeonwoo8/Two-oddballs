using System;
using Unity.Mathematics;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 쿼터뷰 이동. 계산은 <see cref="QuarterViewMovement"/>(순수 C#), 여기서는 입력을 읽고 CharacterController에 적용만 한다.
    /// 위치 동기화는 NetworkTransform(Authority = Owner)이 한다.
    /// 실행: 소유자만. 다른 클라이언트에서는 꺼진다.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : NetworkBehaviour
    {
        [SerializeField] private PlayerMovementSettings _settings;
        [SerializeField] private InputActionReference _moveAction;

        private CharacterController _controller;
        private NetworkTransform _networkTransform;
        private PlayerLocation _location;
        private PlayerAim _aim;
        private PlayerRoller _roller;
        private IMoveSpeedModifier[] _speedModifiers;
        private Transform _cameraTransform;
        private float _verticalVelocity;
        private float _yaw;

        /// <summary>순간이동함 (이동량). 카메라가 미끄러지지 않고 바로 따라오게 할 때. 실행: 소유자, 로컬.</summary>
        public event Action<Vector3> Warped;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _networkTransform = GetComponent<NetworkTransform>();
            _location = GetComponent<PlayerLocation>();
            _aim = GetComponent<PlayerAim>();
            _roller = GetComponent<PlayerRoller>();
            _speedModifiers = GetComponents<IMoveSpeedModifier>();
            enabled = false; // 소유자 확인 전까지는 움직이지 않는다
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner)
            {
                // 남의 캐릭터: 위치는 NetworkTransform이 넣어 준다. 컨트롤러가 끼어들지 않게 끈다.
                _controller.enabled = false;
                return;
            }

            // 클라이언트에서 NGO는 프리팹을 원점에 만든 뒤 스폰 위치로 옮긴다. CharacterController는 내부 위치를
            // 따로 들고 있어(Auto Sync Transforms 꺼짐) 그대로 두면 첫 Move에서 원점(행성 위)으로 되돌아간다.
            // 껐다 켜서 현재 transform 위치로 다시 맞춘다.
            ResyncController();

            _cameraTransform = Camera.main != null ? Camera.main.transform : null;
            _yaw = transform.eulerAngles.y;
            _moveAction.action.Enable();
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            enabled = false;
        }

        /// <summary>
        /// 순간이동. 소유자 권한이라 소유자만 부를 수 있다 (서버는 <see cref="PlayerLocation"/>로 요청).
        /// NetworkTransform.Teleport는 다른 클라에서 보간 없이 바로 옮겨 준다.
        /// 실행: 소유자.
        /// </summary>
        public void Warp(Vector3 position, Quaternion rotation)
        {
            if (!IsOwner) return;

            Vector3 delta = position - transform.position;
            _networkTransform.Teleport(position, rotation, transform.localScale);
            ResyncController();
            _verticalVelocity = 0f;
            _yaw = rotation.eulerAngles.y;
            Warped?.Invoke(delta);
        }

        // transform을 바깥에서 옮긴 뒤(스폰, 순간이동) CharacterController의 내부 위치를 맞춘다
        private void ResyncController()
        {
            _controller.enabled = false;
            _controller.enabled = true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector2 input = _moveAction.action.ReadValue<Vector2>();
            float cameraYaw = _cameraTransform != null ? _cameraTransform.eulerAngles.y : 0f;

            float3 horizontal = QuarterViewMovement.HorizontalVelocity(input, cameraYaw, _settings.MoveSpeed * SpeedMultiplier());

            // 구르는 중: 이동 입력·속도 배율(조준·채굴) 대신 구르기 이동량 (PlayerRoller가 시간으로 계산, 프레임 속도와 무관)
            float2 rollStep = float2.zero;
            bool rolling = _roller != null && _roller.TryTakeRollStep(out rollStep);
            if (rolling) horizontal = dt > 0f ? new float3(rollStep.x, 0f, rollStep.y) / dt : float3.zero;

            _verticalVelocity = _controller.isGrounded
                ? QuarterViewMovement.GroundedVerticalVelocity(_settings.GroundedStickVelocity, math.length(horizontal), _controller.slopeLimit)
                : _verticalVelocity + _settings.Gravity * dt;

            var velocity = new Vector3(horizontal.x, _verticalVelocity, horizontal.z);
            _controller.Move(velocity * dt);

            if (rolling) FaceInstantly(_roller.Direction);
            else UpdateFacing(horizontal, dt);
        }

        // 구르는 중: 커서가 아니라 구르는 방향을 바로 본다 (클립은 앞구르기 하나)
        private void FaceInstantly(float2 direction)
        {
            if (math.lengthsq(direction) < 1e-6f) return;
            _yaw = QuarterViewMovement.YawOf(new float3(direction.x, 0f, direction.y));
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        // 조준 중 느려짐 등 (나중에 Y2 저속·늪도 여기로). 할당 없이 곱한다.
        private float SpeedMultiplier()
        {
            float multiplier = 1f;
            foreach (IMoveSpeedModifier modifier in _speedModifiers) multiplier *= modifier.SpeedMultiplier;
            return multiplier;
        }

        // 행성: 커서(조준) 방향, 우주선 안: 이동 방향 (FacingRule). 회전은 이 컴포넌트만 쓴다.
        private void UpdateFacing(float3 horizontal, float dt)
        {
            PlayerPlace place = _location != null ? _location.Place : PlayerPlace.InShip;
            float2 aim = float2.zero;
            bool hasAim = _aim != null && _aim.TryGetDirection(out aim);

            float2 move = math.lengthsq(horizontal) > 1e-4f ? horizontal.xz : float2.zero;
            float2 facing = FacingRule.TargetDirection(place, move, hasAim, aim);
            if (math.all(facing == float2.zero)) return;

            float turnSpeed = FacingRule.UsesAimTurnSpeed(place, hasAim) ? _settings.AimTurnSpeedDegrees : _settings.TurnSpeedDegrees;
            float targetYaw = QuarterViewMovement.YawOf(new float3(facing.x, 0f, facing.y));
            _yaw = QuarterViewMovement.RotateYawTowards(_yaw, targetYaw, turnSpeed * dt);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }
    }
}
