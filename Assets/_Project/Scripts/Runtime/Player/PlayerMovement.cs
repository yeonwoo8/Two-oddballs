using Unity.Mathematics;
using Unity.Netcode;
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
        private Transform _cameraTransform;
        private float _verticalVelocity;
        private float _yaw;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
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

            float3 horizontal = QuarterViewMovement.HorizontalVelocity(input, cameraYaw, _settings.MoveSpeed);

            _verticalVelocity = _controller.isGrounded
                ? _settings.GroundedStickVelocity
                : _verticalVelocity + _settings.Gravity * dt;

            var velocity = new Vector3(horizontal.x, _verticalVelocity, horizontal.z);
            _controller.Move(velocity * dt);

            if (math.lengthsq(horizontal) > 1e-4f)
            {
                float targetYaw = QuarterViewMovement.YawOf(horizontal);
                _yaw = QuarterViewMovement.RotateYawTowards(_yaw, targetYaw, _settings.TurnSpeedDegrees * dt);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }
        }
    }
}
