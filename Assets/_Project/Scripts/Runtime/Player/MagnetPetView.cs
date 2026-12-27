using Game.Combat;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 어깨 옆을 떠다니는 자석펫 모습. 위치를 동기화하지 않고 각자 주인을 부드럽게 따라가게 그린다 (줍기 판정과 무관).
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
        [Tooltip("이보다 멀어지면 순간이동으로 보고 바로 옆에 붙인다 (m)")]
        [SerializeField, Min(1f)] private float _snapDistance = 6f;

        private PlayerAvatar _avatar;
        private PlayerUnlocks _unlocks;
        private PlayerMagnetPet _pet;
        private Animator _view;
        private Vector3 _position;
        private Vector3 _velocity;
        private Quaternion _rotation;

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _unlocks = GetComponent<PlayerUnlocks>();
            _pet = GetComponent<PlayerMagnetPet>();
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
            _pet.CatchPoint = _view.transform;
            Snap();
        }

        private Vector3 Home => transform.TransformPoint(_offset);

        private void Snap()
        {
            _position = Home;
            _velocity = Vector3.zero;
            _rotation = transform.rotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_view == null || dt <= 0f) return;

            Vector3 home = Home;
            if ((home - _position).sqrMagnitude > _snapDistance * _snapDistance) Snap();
            _position = Vector3.SmoothDamp(_position, home, ref _velocity, _smoothTime, Mathf.Infinity, dt);
            _rotation = Quaternion.RotateTowards(_rotation, transform.rotation, _turnSpeed * dt);

            Vector3 bob = Vector3.up * (Mathf.Sin(Time.time * _bobSpeed) * _bobHeight);
            _view.transform.SetPositionAndRotation(_position + bob, _rotation);
            _view.SetFloat(SpeedHash, _velocity.magnitude);
        }

        private void HandleCollected(Pickup pickup, PlayerAvatar picker, int taken, bool byPet)
        {
            if (byPet && picker == _avatar && _view != null) _view.SetTrigger(CollectHash);
        }
    }
}
