using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터 모델 Animator 구동. 동기화 값은 늘리지 않고 이미 있는 것만 쓴다:
    ///   이동(Speed): 위치 변화로 (서버가 옮기고 NetworkTransform이 보낸 위치)
    ///   공격(Attack): 예고 시작 RPC에 실린 "치는 서버 시각"에 클립의 타격 프레임이 오도록 재생 속도를 맞춘다 → 예고 0.5초가 곧 휘두르기 준비 동작
    ///   맞음(Hit): 체력이 줄 때 (공격 동작 중이면 건너뜀 — 예고가 끊기면 피할 타이밍이 안 보인다)
    /// 실행: 모두, 로컬.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyAnimationDriver : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int AttackSpeedHash = Animator.StringToHash("AttackSpeed");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int AttackStateHash = Animator.StringToHash("Attack");

        [SerializeField] private Animator _animator;
        [Tooltip("Attack 클립에서 타격 프레임까지 (초, 1배속). 젬링: 30fps 9~10프레임 ≈ 0.32초")]
        [SerializeField, Min(0.01f)] private float _attackHitTime = 0.32f;
        [Tooltip("맞을 때마다 움찔한다. 큰 몬스터는 꺼서 연사에 계속 움찔거리지 않게")]
        [SerializeField] private bool _flinchOnHit = true;
        [Tooltip("이보다 빠른 한 프레임 이동은 순간이동으로 보고 무시 (m/s)")]
        [SerializeField, Min(0f)] private float _teleportSpeed = 30f;
        [SerializeField, Min(0f)] private float _smoothTime = 0.08f;

        private Enemy _enemy;
        private EnemyAttack _attack;
        private Vector3 _lastPosition;
        private float _speed;
        private float _speedVelocity;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _attack = GetComponent<EnemyAttack>();
            if (_attack != null) _attack.WindupStarted += HandleWindup;
            _enemy.HealthChanged += HandleHealthChanged;
            _lastPosition = transform.position;
        }

        private void OnDestroy()
        {
            if (_attack != null) _attack.WindupStarted -= HandleWindup;
            _enemy.HealthChanged -= HandleHealthChanged;
        }

        private void OnEnable() => _lastPosition = transform.position;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 delta = transform.position - _lastPosition;
            _lastPosition = transform.position;
            delta.y = 0f;
            float raw = delta.magnitude / dt;
            if (raw > _teleportSpeed) raw = 0f;
            _speed = Mathf.SmoothDamp(_speed, raw, ref _speedVelocity, _smoothTime, Mathf.Infinity, dt);
            _animator.SetFloat(SpeedHash, _speed);
        }

        // 예고 시작: 지금부터 치는 시각까지 = 클립의 타격 프레임까지가 되게 속도를 정한다
        private void HandleWindup(double strikeServerTime)
        {
            NetworkManager nm = NetworkManager.Singleton;
            double remaining = nm != null ? strikeServerTime - nm.ServerTime.Time : _attackHitTime;
            float speed = remaining > 0.05 ? Mathf.Clamp(_attackHitTime / (float)remaining, 0.25f, 4f) : 1f;
            _animator.SetFloat(AttackSpeedHash, speed);
            _animator.ResetTrigger(HitHash);
            _animator.SetTrigger(AttackHash);
        }

        private void HandleHealthChanged(int previous, int current)
        {
            if (!_flinchOnHit || current >= previous || current <= 0) return;
            if (_animator.GetCurrentAnimatorStateInfo(0).shortNameHash == AttackStateHash) return;
            _animator.SetTrigger(HitHash);
        }
    }
}
