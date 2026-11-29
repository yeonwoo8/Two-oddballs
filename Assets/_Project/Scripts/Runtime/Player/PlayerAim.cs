using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 커서가 가리키는 바닥 지점 쪽 수평 조준 방향. 사격(<see cref="Game.Combat.PlayerShooter"/>)과
    /// 몸 방향(<see cref="PlayerMovement"/>)이 같은 값을 쓰도록 한곳에서 계산한다 (프레임당 한 번, 결과 캐시).
    /// 회전은 NetworkTransform이 동기화하므로 동료 화면에서도 내 조준 방향이 보인다.
    /// 실행: 소유자.
    /// </summary>
    public sealed class PlayerAim : NetworkBehaviour
    {
        [Tooltip("커서 위치 (Player/Point)")]
        [SerializeField] private InputActionReference _pointAction;
        [Tooltip("커서가 캐릭터에서 이보다 가까우면 조준 없음으로 본다 (m)")]
        [SerializeField, Min(0f)] private float _deadZone = 0.3f;

        private Camera _camera;
        private int _cachedFrame = -1;
        private bool _cachedHasAim;
        private float2 _cachedDirection;

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _camera = Camera.main;
            _pointAction.action.Enable();
        }

        /// <summary>이번 프레임의 조준 방향 (XZ, 단위 벡터). 소유자가 아니거나 커서가 캐릭터 위면 false.</summary>
        public bool TryGetDirection(out float2 direction)
        {
            if (_cachedFrame != Time.frameCount)
            {
                _cachedFrame = Time.frameCount;
                _cachedHasAim = Compute(out _cachedDirection);
            }
            direction = _cachedDirection;
            return _cachedHasAim;
        }

        private bool Compute(out float2 direction)
        {
            direction = float2.zero;
            if (!IsOwner || _camera == null) return false;

            Ray ray = _camera.ScreenPointToRay(_pointAction.action.ReadValue<Vector2>());
            if (ray.direction.y > -1e-4f) return false; // 하늘을 가리킴

            Vector3 position = transform.position;
            float t = (position.y - ray.origin.y) / ray.direction.y;
            // 바닥면이 카메라 뒤: 순간이동 직후 카메라가 아직 못 따라온 프레임(우주선 y −300 → 행성 y 0).
            // 그대로 쓰면 교점이 반대편에 생겨 탄이 뒤로 나간다.
            if (t <= 0f) return false;
            Vector3 hit = ray.origin + ray.direction * t;
            float2 delta = new float2(hit.x - position.x, hit.z - position.z);
            if (math.lengthsq(delta) < _deadZone * _deadZone) return false;

            direction = math.normalize(delta);
            return true;
        }
    }
}
