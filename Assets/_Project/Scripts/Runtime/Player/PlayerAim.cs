using Game.Combat;
using Game.Level;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 커서가 몬스터(몸통·머리)를 가리키면 그 몬스터 쪽, 아니면 커서가 가리키는 바닥 지점 쪽 수평 조준 방향.
    /// 쿼터뷰는 비스듬히 내려다보므로 몬스터 머리 위 커서의 "바닥 지점"은 몬스터보다 한참 뒤다 → 몬스터를 먼저 고른다
    /// (Hitbox 레이어에 <c>Physics.RaycastNonAlloc</c> → <see cref="HitboxPicking"/>).
    /// 머리를 가리켰으면 그 몬스터 번호를 같이 기억해 발사에 싣는다 (헤드샷). 사격(<see cref="Game.Combat.PlayerShooter"/>)과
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
        [Tooltip("커서로 노릴 수 있는 부위 레이어 (몬스터의 머리·몸통 트리거)")]
        [SerializeField] private LayerMask _hitboxMask;
        [Tooltip("커서 광선 길이 (m)")]
        [SerializeField, Min(1f)] private float _pickDistance = 200f;

        private const int MaxPickHits = 16;
        private readonly RaycastHit[] _rayHits = new RaycastHit[MaxPickHits];
        private readonly ulong[] _pickOwners = new ulong[MaxPickHits];
        private readonly AimZone[] _pickZones = new AimZone[MaxPickHits];
        private readonly float[] _pickDistances = new float[MaxPickHits];
        private readonly IBoltTarget[] _pickTargets = new IBoltTarget[MaxPickHits];

        private PlayerLocation _location;
        private Camera _camera;
        private int _cachedFrame = -1;
        private bool _cachedHasAim;
        private float2 _cachedDirection;
        private AimZone _cachedZone;
        private ulong _cachedTargetId;

        private void Awake() => _location = GetComponent<PlayerLocation>();

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _camera = Camera.main;
            _pointAction.action.Enable();
        }

        /// <summary>이번 프레임의 조준 방향 (XZ, 단위 벡터). 소유자가 아니거나 커서가 캐릭터 위면 false.</summary>
        public bool TryGetDirection(out float2 direction)
        {
            Refresh();
            direction = _cachedDirection;
            return _cachedHasAim;
        }

        /// <summary>이번 프레임 커서가 가리키는 몬스터 부위 (없으면 None). 조준점 표시·헤드샷용. 소유자.</summary>
        public AimZone HoverZone
        {
            get { Refresh(); return _cachedZone; }
        }

        /// <summary>이번 프레임 커서가 가리키는 몬스터 번호 (<see cref="IBoltTarget.BoltTargetId"/>, 없으면 0). 소유자.</summary>
        public ulong HoverTargetId
        {
            get { Refresh(); return _cachedTargetId; }
        }

        /// <summary>커서 화면 좌표 (조준점 UI). 소유자.</summary>
        public Vector2 PointerScreenPosition => _pointAction.action.ReadValue<Vector2>();

        private void Refresh()
        {
            if (_cachedFrame == Time.frameCount) return;
            _cachedFrame = Time.frameCount;
            _cachedHasAim = Compute(out _cachedDirection, out _cachedZone, out _cachedTargetId);
        }

        private bool Compute(out float2 direction, out AimZone zone, out ulong targetId)
        {
            direction = float2.zero;
            zone = AimZone.None;
            targetId = 0;
            if (!IsOwner || _camera == null) return false;

            Ray ray = _camera.ScreenPointToRay(_pointAction.action.ReadValue<Vector2>());
            Vector3 position = transform.position;

            // 1) 커서가 몬스터를 가리키면 가장 가까운 것 (할당 없이 인덱스로 돈다)
            if (TryPickTarget(ray, out float2 targetPosition, out zone, out targetId))
            {
                if (TryDirectionTo(targetPosition, position, out direction)) return true;
                zone = AimZone.None; // 몬스터가 내 발밑: 방향을 정할 수 없다 → 바닥 조준으로
                targetId = 0;
            }

            // 2) 둥근 행성 위: 커서 아래 땅 (지평선 너머 하늘을 가리켜도 방향은 나온다)
            PlanetGround ground = PlanetGround.Current;
            if (ground != null && !ground.Surface.IsFlat && _location.Place == PlayerPlace.OnPlanet)
                return ground.Surface.TryPoint(ray.origin, ray.direction, out float2 point) && TryDirectionTo(point, position, out direction);

            // 3) 평평한 바닥 (우주선 안, 평지 행성): 발 높이의 평면
            if (ray.direction.y > -1e-4f) return false; // 하늘을 가리킴

            float t = (position.y - ray.origin.y) / ray.direction.y;
            // 바닥면이 카메라 뒤: 순간이동 직후 카메라가 아직 못 따라온 프레임(우주선 y −300 → 행성 y 0).
            // 그대로 쓰면 교점이 반대편에 생겨 탄이 뒤로 나간다.
            if (t <= 0f) return false;
            Vector3 hit = ray.origin + ray.direction * t;
            return TryDirectionTo(new float2(hit.x, hit.z), position, out direction);
        }

        // 캐릭터에서 그 지점 쪽 방향. 너무 가까우면 false
        private bool TryDirectionTo(float2 point, Vector3 from, out float2 direction)
        {
            float2 delta = point - new float2(from.x, from.z);
            bool far = math.lengthsq(delta) >= _deadZone * _deadZone;
            direction = far ? math.normalize(delta) : float2.zero;
            return far;
        }

        // 커서 광선이 닿은 히트박스(트리거)를 모아 순수 규칙으로 고른다 (할당 없음: NonAlloc + 미리 만든 배열 + 등록표 조회)
        private bool TryPickTarget(Ray ray, out float2 targetPosition, out AimZone zone, out ulong targetId)
        {
            targetPosition = float2.zero;
            zone = AimZone.None;
            targetId = 0;
            int hitCount = Physics.RaycastNonAlloc(ray, _rayHits, _pickDistance, _hitboxMask, QueryTriggerInteraction.Collide);
            int count = 0;
            for (int i = 0; i < hitCount; i++)
            {
                if (!Hitbox.TryGet(_rayHits[i].collider, out Hitbox hitbox)) continue;
                IBoltTarget owner = hitbox.Owner;
                if (owner == null || !owner.IsBoltTargetActive) continue; // 죽는 중인 몬스터
                _pickOwners[count] = owner.BoltTargetId;
                _pickZones[count] = hitbox.Zone;
                _pickDistances[count] = _rayHits[i].distance;
                _pickTargets[count] = owner;
                count++;
            }

            int picked = HitboxPicking.Pick(_pickOwners, _pickZones, _pickDistances, count, out zone);
            if (picked >= 0)
            {
                targetPosition = _pickTargets[picked].BoltTargetPosition;
                targetId = _pickOwners[picked];
            }
            System.Array.Clear(_pickTargets, 0, count); // 참조를 붙잡아 두지 않게
            return picked >= 0;
        }
    }
}
