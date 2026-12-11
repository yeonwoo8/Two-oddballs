using Game.Combat;
using Unity.Netcode;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 외형 Animator에 이동 속도를 넣는다. 속도는 입력이 아니라 위치 변화로 구한다:
    /// <see cref="PlayerMovement"/>는 소유자에게서만 돌기 때문에, 남의 캐릭터도 같은 코드로 움직이게 하려면
    /// NetworkTransform이 옮겨 준 위치를 보는 게 맞다. 동기화 값을 늘리지 않는다.
    /// 사격 동작(Shoot, 팔만 움직이는 레이어)은 이 플레이어의 탄이 내 화면에 생길 때 튼다 — 이미 동기화되는 발사 이벤트를 재사용.
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(PlayerSkin))]
    public sealed class PlayerAnimationDriver : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int ShootHash = Animator.StringToHash("Shoot");

        [Tooltip("이보다 빠른 한 프레임 이동은 순간이동으로 보고 무시한다 (m/s).")]
        [SerializeField, Min(0f)] private float _teleportSpeed = 30f;
        [Tooltip("속도 변화를 부드럽게 (초). 원격 캐릭터의 위치 보간이 고르지 않아 Run/Idle이 깜빡이는 것을 막는다.")]
        [SerializeField, Min(0f)] private float _smoothTime = 0.08f;

        private PlayerSkin _skin;
        private NetworkObject _networkObject;
        private Animator _animator;
        private Vector3 _lastPosition;
        private float _speed;
        private float _speedVelocity;

        private void Awake()
        {
            _skin = GetComponent<PlayerSkin>();
            _networkObject = GetComponent<NetworkObject>();
            _skin.VisualChanged += HandleVisualChanged;
            BoltRequests.SpawnRequested += HandleBoltSpawned;
            enabled = false; // 외형(Animator)이 생기면 켠다
        }

        private void OnDestroy()
        {
            if (_skin != null) _skin.VisualChanged -= HandleVisualChanged;
            BoltRequests.SpawnRequested -= HandleBoltSpawned;
        }

        // 내 화면에 이 플레이어의 탄이 생김 (소유자 예측·원격 발사 모두) → 쏘는 동작
        private void HandleBoltSpawned(BoltSpawn spawn)
        {
            if (_animator == null || _networkObject == null || !_networkObject.IsSpawned) return;
            if (spawn.Shooter != _networkObject.OwnerClientId) return;
            _animator.SetTrigger(ShootHash);
        }

        private void HandleVisualChanged(GameObject visual)
        {
            _animator = visual != null ? visual.GetComponentInChildren<Animator>() : null;
            _lastPosition = transform.position;
            _speed = 0f;
            _speedVelocity = 0f;
            enabled = _animator != null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 position = transform.position;
            Vector3 delta = position - _lastPosition;
            _lastPosition = position;
            delta.y = 0f;

            float rawSpeed = delta.magnitude / dt;
            if (rawSpeed > _teleportSpeed) rawSpeed = 0f;

            _speed = Mathf.SmoothDamp(_speed, rawSpeed, ref _speedVelocity, _smoothTime, Mathf.Infinity, dt);
            _animator.SetFloat(SpeedHash, _speed);
        }
    }
}
