using Game.Combat;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 자석펫 모습. 평소에는 어깨 옆을 떠다니고, 주웠다는 알림이 오면 뭉치까지 날아가 물고 주인에게 돌아온다.
    /// 줍기는 서버가 이미 끝냈으므로(<see cref="PlayerMagnetPet"/>) 위치를 동기화하지 않고 각자 그린다.
    /// 펫을 산 순간(또는 재접속으로 되돌아온 순간) 나타난다.
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar), typeof(PlayerUnlocks), typeof(PlayerMagnetPet))]
    public sealed class MagnetPetView : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int CollectHash = Animator.StringToHash("Collect");

        [Tooltip("펫 모습 (Animator: Speed, Collect)")]
        [SerializeField] private Animator _petPrefab;
        [Tooltip("주인 기준 떠 있는 자리 (m, 주인이 보는 방향 기준)")]
        [SerializeField] private Vector3 _offset = new Vector3(-0.9f, 1.7f, -0.3f);
        [SerializeField, Min(0.01f)] private float _smoothTime = 0.2f;
        [SerializeField, Min(0f)] private float _bobHeight = 0.08f;
        [SerializeField, Min(0f)] private float _bobSpeed = 2.2f;
        [Tooltip("도는 빠르기 (도/초)")]
        [SerializeField, Min(0f)] private float _turnSpeed = 540f;
        [Tooltip("주인이 한 프레임에 이보다 멀리 옮겨지면 순간이동으로 보고 바로 옆에 붙인다 (m)")]
        [SerializeField, Min(1f)] private float _snapDistance = 6f;

        [Header("물어 오기")]
        [Tooltip("날아가는 빠르기 (m/s). 기다리는 뭉치가 하나 늘 때마다 절반씩 더 빨라진다")]
        [SerializeField, Min(1f)] private float _fetchSpeed = 13f;
        [SerializeField, Min(1f)] private float _maxFetchSpeed = 30f;
        [Tooltip("빨라지는 정도 (m/s²)")]
        [SerializeField, Min(1f)] private float _fetchAcceleration = 90f;
        [Tooltip("자석이 이 거리(m) 안에 오면 뭉치가 붙는다")]
        [SerializeField, Min(0.05f)] private float _grabReach = 0.45f;
        [Tooltip("펫 중심에서 자석까지 아래로 (m)")]
        [SerializeField, Min(0f)] private float _magnetDrop = 0.45f;
        [Tooltip("돌아와서 이 거리(m) 안이면 뭉치를 넘긴다")]
        [SerializeField, Min(0.05f)] private float _deliverReach = 0.6f;
        [Tooltip("뭉치가 들어가는 높이 (m, 주인 발 기준)")]
        [SerializeField, Min(0f)] private float _ownerHeight = 1f;

        private PlayerAvatar _avatar;
        private PlayerUnlocks _unlocks;
        private PlayerMagnetPet _pet;
        private Animator _view;
        private Vector3 _position;
        private MagnetPetCargo _cargo;
        private Vector3 _velocity;
        private Vector3 _lastOwner;
        private float _speed;
        private Quaternion _rotation;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _unlocks = GetComponent<PlayerUnlocks>();
            _pet = GetComponent<PlayerMagnetPet>();
            _cargo = new MagnetPetCargo(transform);
            _unlocks.Changed += Refresh;
            Pickup.Collected += HandleCollected;
        }

        private void Start() => Refresh(); // 늦게 들어온 사람: 이미 가진 상태로 스폰된다

        private void OnDestroy()
        {
            _unlocks.Changed -= Refresh;
            Pickup.Collected -= HandleCollected;
        }

        private void Refresh()
        {
            if (_view != null || !_pet.Owned) return;
            _view = Instantiate(_petPrefab, transform); // 주인과 함께 사라지게 자식으로 두고, 자리는 LateUpdate가 월드로 정한다
            _pet.IsShown = true;
            _lastOwner = transform.position;
            Snap();
        }

        private Vector3 Home => transform.TransformPoint(_offset);

        private Vector3 Magnet => _position + Vector3.down * _magnetDrop;

        private void Snap()
        {
            _cargo.Clear();
            _position = Home;
            _velocity = Vector3.zero;
            _speed = 0f;
            _rotation = transform.rotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_view == null || dt <= 0f) return;

            Vector3 owner = transform.position;
            if ((owner - _lastOwner).sqrMagnitude > _snapDistance * _snapDistance) Snap();
            _lastOwner = owner;

            Vector3 before = _position;
            if (_cargo.Waiting > 0 || _cargo.Held > 0) Fetch(dt);
            else Follow(dt);

            Vector3 moved = _position - before;
            float speed = moved.magnitude / dt;
            moved.y = 0f;
            bool looksAhead = _cargo.Waiting + _cargo.Held > 0 && moved.sqrMagnitude > 1e-6f;
            Quaternion facing = looksAhead ? Quaternion.LookRotation(moved) : transform.rotation;
            _rotation = Quaternion.RotateTowards(_rotation, facing, _turnSpeed * (looksAhead ? 2f : 1f) * dt);

            Vector3 bob = Vector3.up * (Mathf.Sin(Time.time * _bobSpeed) * _bobHeight);
            _view.transform.SetPositionAndRotation(_position + bob, _rotation);
            _view.SetFloat(SpeedHash, speed);
            _cargo.Tick(Magnet + bob, owner + Vector3.up * _ownerHeight, dt);
        }

        private void Follow(float dt) => _position = Vector3.SmoothDamp(_position, Home, ref _velocity, _smoothTime, Mathf.Infinity, dt);

        // 기다리는 뭉치를 가까운 것부터 들르고, 다 물었으면 주인에게
        private void Fetch(float dt)
        {
            bool goingOut = _cargo.TryGetNearest(Magnet, out Vector3 pile);
            Vector3 target = goingOut ? pile + Vector3.up * _magnetDrop : Home;

            float wanted = Mathf.Min(_maxFetchSpeed, _fetchSpeed * (1f + 0.5f * Mathf.Max(0, _cargo.Waiting - 1)));
            _speed = Mathf.MoveTowards(_speed, wanted, _fetchAcceleration * dt);
            Vector3 next = Vector3.MoveTowards(_position, target, _speed * dt);
            _velocity = (next - _position) / dt; // 다 끝나고 따라다니기로 이어질 때 속도가 끊기지 않게
            _position = next;

            if (goingOut)
            {
                if (_cargo.Grab(Magnet, _grabReach)) _view.SetTrigger(CollectHash);
            }
            else if ((Home - _position).sqrMagnitude <= _deliverReach * _deliverReach)
            {
                _cargo.Deliver();
                _speed = 0f;
            }
        }

        private void HandleCollected(Pickup pickup, PlayerAvatar picker, int taken, bool byPet)
        {
            if (byPet && picker == _avatar && _view != null) _cargo.Add(pickup);
        }
    }
}
