using System.Collections.Generic;
using Game.Level;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 융합 합체 구체 → 유도탄. 공명 게이지가 있을 때만 만들어진다(게이지는 반응 폭발로 충전, 다음 단계).
    ///   Forming: 두 사람 총구에서 탄이 하나씩 교차점으로 날아온다 (시각만으로 정해져 각자 화면에서 그린다)
    ///   Ready:   합체 완료. 잠깐(초안 1.5초) 떠서 힘을 모은다
    ///   Launched: 스스로 출발. 서버가 구체에서 가장 가까운 적을 골라 유도 (적 위치에 의존 → 결정적이지 않아 서버 권한,
    ///            위치는 NetworkTransform으로 동기화). 맞거나 시간이 다 되면 폭발
    /// 융합은 드물고(한 번에 하나, 공명 게이지) 상태가 있어 에너지탄과 달리 네트워크 오브젝트로 둔다.
    /// 실행: 상태·유도·피해 서버, 표시 모두.
    /// </summary>
    public sealed class FusionOrb : NetworkBehaviour
    {
        private static readonly List<FusionOrb> _active = new List<FusionOrb>();

        [SerializeField] private FusionSettings _settings;
        [SerializeField] private WeaponData _weapon;
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _tracerA;
        [SerializeField] private Transform _tracerB;
        [SerializeField] private FusionBlastView _blastPrefab;
        [Tooltip("폭발 때 화면 흔들림 (카메라에 CinemachineImpulseListener)")]
        [SerializeField] private Unity.Cinemachine.CinemachineImpulseSource _shake;

        private readonly NetworkVariable<Vector2> _originA = new NetworkVariable<Vector2>();
        private readonly NetworkVariable<Vector2> _originB = new NetworkVariable<Vector2>();
        private readonly NetworkVariable<double> _firedAt = new NetworkVariable<double>();
        private readonly NetworkVariable<double> _formedAt = new NetworkVariable<double>();
        private readonly NetworkVariable<double> _launchAt = new NetworkVariable<double>();

        // 서버: 스폰 전에 받아 두었다가 OnNetworkSpawn에서 NetworkVariable에 쓴다 (스폰 전 쓰기는 NGO 경고)
        private float2 _pendingOriginA, _pendingOriginB, _fallbackDirection;
        private double _pendingFiredAt;
        private ulong _fuserClientId; // 융합한 사람 (폭발 피해의 출처. 구체는 서버 소유라 OwnerClientId는 호스트)
        private float2 _direction;
        private bool _homingStarted;
        private IBoltTarget _target;
        private readonly List<IBoltTarget> _candidates = new List<IBoltTarget>();
        private readonly List<float2> _candidatePositions = new List<float2>();

        /// <summary>지금 떠 있는 구체들 (보통 0~1개).</summary>
        public static IReadOnlyList<FusionOrb> Active => _active;

        public FusionOrbPhase Phase =>
            FusionOrbRules.PhaseAt(NetworkManager.ServerTime.Time, _formedAt.Value, _launchAt.Value);

        /// <summary>서버: 스폰 직전에 부른다.</summary>
        public void ServerInit(float2 originA, float2 originB, float2 fallbackDirection, double firedAt, ulong fuserClientId)
        {
            _fuserClientId = fuserClientId;
            _pendingOriginA = originA;
            _pendingOriginB = originB;
            _fallbackDirection = math.normalizesafe(fallbackDirection, new float2(0f, 1f));
            _pendingFiredAt = firedAt;
        }

        public override void OnNetworkSpawn()
        {
            _active.Add(this);
            if (IsServer)
            {
                float2 point = new float2(transform.position.x, transform.position.z);
                double formed = FusionOrbRules.FormedAt(_pendingFiredAt, _pendingOriginA, _pendingOriginB, point, _weapon.BoltSpeed);
                _originA.Value = _pendingOriginA;
                _originB.Value = _pendingOriginB;
                _firedAt.Value = _pendingFiredAt;
                _formedAt.Value = formed;
                _launchAt.Value = formed + _settings.OrbLaunchDelay;
            }
            UpdateView();
        }

        public override void OnNetworkDespawn() => _active.Remove(this);

        // 서버: 출발 순간 목표를 고르고 처음 방향을 정한다
        private void StartHoming()
        {
            _homingStarted = true;
            _target = PickTarget();
            float2 here = Here();
            _direction = _target != null ? math.normalizesafe(_target.BoltTargetPosition - here, _fallbackDirection) : _fallbackDirection;
            Debug.Log($"[Fusion] 유도탄 출발 → 목표 {(_target != null ? "있음" : "없음(직진)")}");
        }

        private void Update()
        {
            if (IsServer) ServerUpdate();
        }

        // 겉모습은 NetworkTransform이 이번 프레임 위치(X·Z)를 넣은 뒤에
        private void LateUpdate()
        {
            if (IsSpawned) UpdateView(); // 이번 프레임에 폭발해 디스폰됐으면 더 만지지 않는다
        }

        private void ServerUpdate()
        {
            if (Phase != FusionOrbPhase.Launched) return;
            if (!_homingStarted) StartHoming();

            // 목표가 먼저 죽으면 다시 고른다
            if (_target == null || !_target.IsBoltTargetActive) _target = PickTarget();

            float2 position = Here();
            float2 targetPosition = _target != null ? _target.BoltTargetPosition : float2.zero;
            FusionOrbRules.HomingStep(ref position, ref _direction, _target != null, targetPosition,
                _settings.HomingSpeed, _settings.HomingTurnRate, Time.deltaTime);
            transform.position = OverGround(position);

            bool hit = _target != null
                && math.distance(position, targetPosition) <= _settings.OrbRadius + _target.BoltTargetRadius;
            bool timeout = NetworkManager.ServerTime.Time - _launchAt.Value >= _settings.HomingMaxSeconds;
            if (hit || timeout) Explode(position);
        }

        // 구체에서 가장 가까운 적 (엘리트 우선은 엘리트가 생기면 여기서)
        private IBoltTarget PickTarget()
        {
            _candidates.Clear();
            _candidatePositions.Clear();
            foreach (IBoltTarget t in BoltTargets.All)
            {
                if (!t.IsBoltTargetActive) continue;
                _candidates.Add(t);
                _candidatePositions.Add(t.BoltTargetPosition);
            }
            int index = FusionOrbRules.PickNearest(Here(), _candidatePositions, _settings.TargetSearchRadius);
            return index >= 0 ? _candidates[index] : null;
        }

        private void Explode(float2 point)
        {
            if (CraterSync.Current != null) CraterSync.Current.ServerDig(point); // 피해보다 먼저: 죽은 몬스터의 보석이 파인 바닥에 놓이게
            AreaDamage.ServerApply(point, transform.position.y, _settings.BlastRadius, _settings.BlastDamage, _fuserClientId);
            BlastRpc(new Vector3(point.x, transform.position.y, point.y)); // 디스폰 전에 보낸다
            NetworkObject.Despawn(destroy: true);
        }

        // 궁극기급 폭발: 크게 터지고 화면이 흔들린다 (각자 로컬)
        [Rpc(SendTo.Everyone)]
        private void BlastRpc(Vector3 center)
        {
            Instantiate(_blastPrefab, center, Quaternion.identity).Play(_settings.BlastRadius);
            if (_shake != null) _shake.GenerateImpulseWithForce(_settings.ShakeForce);
        }

        // 단계별 겉모습: 날아오는 두 탄 → 합체 구체(사라지기 직전 깜빡임) → 유도 중 구체
        private void UpdateView()
        {
            double now = NetworkManager != null ? NetworkManager.ServerTime.Time : 0.0;
            FusionOrbPhase phase = FusionOrbRules.PhaseAt(now, _formedAt.Value, _launchAt.Value);
            float2 point = Here();
            transform.position = OverGround(point); // 높이는 보내지 않고 각자 땅 공식으로

            bool forming = phase == FusionOrbPhase.Forming;
            PlaceTracer(_tracerA, _originA.Value, point, now, forming);
            PlaceTracer(_tracerB, _originB.Value, point, now, forming);

            bool showBody = !forming;
            if (_body.gameObject.activeSelf != showBody) _body.gameObject.SetActive(showBody);
            if (showBody)
            {
                // 떠 있는 동안 점점 빨리 맥박 (곧 출발)
                float pulse = phase == FusionOrbPhase.Ready ? 1f + 0.1f * math.sin((float)(now - _formedAt.Value) * 20f) : 1f;
                _body.localScale = Vector3.one * (_settings.OrbRadius * 2f * pulse);
            }
        }

        private void PlaceTracer(Transform tracer, Vector2 origin, float2 point, double now, bool forming)
        {
            float2 from = origin;
            float travel = math.distance(from, point) / _weapon.BoltSpeed;
            float t = travel > 1e-4f ? (float)math.saturate((now - _firedAt.Value) / travel) : 1f;
            bool show = forming && t < 1f;
            if (tracer.gameObject.activeSelf != show) tracer.gameObject.SetActive(show);
            if (!show) return;
            tracer.position = PlanetGround.PointOn(PlanetGround.ShotFrom(from, _weapon.MuzzleHeight), math.lerp(from, point, t));
        }

        private Vector3 OverGround(float2 xz) => PlanetGround.PointAboveUndug(xz, _weapon.MuzzleHeight);

        private float2 Here() => new float2(transform.position.x, transform.position.z);
    }
}
