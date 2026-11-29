using System.Collections.Generic;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 융합 합체 구체 → 유도탄.
    ///   Forming: 두 사람 총구에서 탄이 하나씩 교차점으로 날아온다 (시각만으로 정해져 각자 화면에서 그린다)
    ///   Ready:   합체 완료. 둘 중 누구든 좌클릭하면 발사. 아무도 안 쏘면 몇 초 뒤 사라진다
    ///   Launched: 서버가 구체에서 가장 가까운 적을 골라 유도 (적 위치에 의존 → 결정적이지 않아 서버 권한,
    ///            위치는 NetworkTransform으로 동기화). 맞거나 시간이 다 되면 폭발
    /// 융합은 드물고(한 번에 하나, 쿨타임) 상태가 있어 에너지탄과 달리 네트워크 오브젝트로 둔다.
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

        private readonly NetworkVariable<Vector2> _originA = new NetworkVariable<Vector2>();
        private readonly NetworkVariable<Vector2> _originB = new NetworkVariable<Vector2>();
        private readonly NetworkVariable<double> _firedAt = new NetworkVariable<double>();
        private readonly NetworkVariable<double> _formedAt = new NetworkVariable<double>();
        private readonly NetworkVariable<double> _expiresAt = new NetworkVariable<double>();
        private readonly NetworkVariable<bool> _launched = new NetworkVariable<bool>();

        // 서버: 스폰 전에 받아 두었다가 OnNetworkSpawn에서 NetworkVariable에 쓴다 (스폰 전 쓰기는 NGO 경고)
        private float2 _pendingOriginA, _pendingOriginB, _fallbackDirection;
        private double _pendingFiredAt;
        private float2 _direction;
        private double _launchedAt;
        private IBoltTarget _target;
        private readonly List<IBoltTarget> _candidates = new List<IBoltTarget>();
        private readonly List<float2> _candidatePositions = new List<float2>();
        private readonly List<IBoltTarget> _blastTargets = new List<IBoltTarget>();

        /// <summary>지금 떠 있는 구체들 (보통 0~1개).</summary>
        public static IReadOnlyList<FusionOrb> Active => _active;

        public FusionOrbPhase Phase =>
            FusionOrbRules.PhaseAt(NetworkManager.ServerTime.Time, _formedAt.Value, _expiresAt.Value, _launched.Value);

        /// <summary>이 컴퓨터 기준으로 발사할 수 있는 구체가 있으면 준다.</summary>
        public static bool TryGetReady(out FusionOrb orb)
        {
            foreach (FusionOrb o in _active)
            {
                if (!o.IsSpawned || o.Phase != FusionOrbPhase.Ready) continue;
                orb = o;
                return true;
            }
            orb = null;
            return false;
        }

        /// <summary>서버: 스폰 직전에 부른다.</summary>
        public void ServerInit(float2 originA, float2 originB, float2 fallbackDirection, double firedAt)
        {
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
                _expiresAt.Value = formed + _settings.OrbReadySeconds;
            }
            UpdateView();
        }

        public override void OnNetworkDespawn() => _active.Remove(this);

        /// <summary>둘 중 누구든 좌클릭: 발사를 서버에 요청한다.</summary>
        public void RequestLaunch() => LaunchRpc();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void LaunchRpc(RpcParams rpcParams = default)
        {
            if (Phase != FusionOrbPhase.Ready) return; // 이미 발사됐거나 아직 합체 전·사라짐
            _launched.Value = true;
            _launchedAt = NetworkManager.ServerTime.Time;
            _target = PickTarget();
            float2 here = Here();
            _direction = _target != null ? math.normalizesafe(_target.BoltTargetPosition - here, _fallbackDirection) : _fallbackDirection;
            Debug.Log($"[Fusion] client {rpcParams.Receive.SenderClientId} 발사 → 목표 {(_target != null ? "있음" : "없음(직진)")}");
        }

        private void Update()
        {
            if (IsServer) ServerUpdate();
            UpdateView();
        }

        private void ServerUpdate()
        {
            FusionOrbPhase phase = Phase;
            if (phase == FusionOrbPhase.Expired)
            {
                NetworkObject.Despawn(destroy: true);
                return;
            }
            if (phase != FusionOrbPhase.Launched) return;

            // 목표가 먼저 죽으면 다시 고른다
            if (_target == null || !_target.IsBoltTargetActive) _target = PickTarget();

            float2 position = Here();
            float2 targetPosition = _target != null ? _target.BoltTargetPosition : float2.zero;
            FusionOrbRules.HomingStep(ref position, ref _direction, _target != null, targetPosition,
                _settings.HomingSpeed, _settings.HomingTurnRate, Time.deltaTime);
            transform.position = new Vector3(position.x, transform.position.y, position.y);

            bool hit = _target != null
                && math.distance(position, targetPosition) <= _settings.OrbRadius + _target.BoltTargetRadius;
            bool timeout = NetworkManager.ServerTime.Time - _launchedAt >= _settings.HomingMaxSeconds;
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
            _blastTargets.Clear();
            _blastTargets.AddRange(BoltTargets.All); // 피해로 죽으면 목록이 바뀌므로 복사해서 돈다
            Vector3 center = new Vector3(point.x, transform.position.y, point.y);
            foreach (IBoltTarget target in _blastTargets)
            {
                if (!target.IsBoltTargetActive || !(target is IDamageable damageable)) continue;
                float reach = _settings.BlastRadius + target.BoltTargetRadius;
                if (math.distancesq(target.BoltTargetPosition, point) > reach * reach) continue;
                damageable.ServerApplyDamage(new DamageInfo(_settings.BlastDamage, OwnerClientId, center));
            }
            BlastRpc(center); // 디스폰 전에 보낸다
            NetworkObject.Despawn(destroy: true);
        }

        [Rpc(SendTo.Everyone)]
        private void BlastRpc(Vector3 center) => Instantiate(_blastPrefab, center, Quaternion.identity).Play(_settings.BlastRadius);

        // 단계별 겉모습: 날아오는 두 탄 → 합체 구체(사라지기 직전 깜빡임) → 유도 중 구체
        private void UpdateView()
        {
            double now = NetworkManager != null ? NetworkManager.ServerTime.Time : 0.0;
            FusionOrbPhase phase = FusionOrbRules.PhaseAt(now, _formedAt.Value, _expiresAt.Value, _launched.Value);
            float2 point = Here();
            float height = transform.position.y;

            bool forming = phase == FusionOrbPhase.Forming;
            PlaceTracer(_tracerA, _originA.Value, point, height, now, forming);
            PlaceTracer(_tracerB, _originB.Value, point, height, now, forming);

            bool showBody = !forming;
            if (phase == FusionOrbPhase.Ready && _expiresAt.Value - now < 0.75)
                showBody = ((int)(now * 10.0) & 1) == 0; // 곧 사라짐
            if (_body.gameObject.activeSelf != showBody) _body.gameObject.SetActive(showBody);
            if (showBody)
            {
                float pulse = phase == FusionOrbPhase.Ready ? 1f + 0.08f * math.sin((float)now * 12f) : 1f;
                _body.localScale = Vector3.one * (_settings.OrbRadius * 2f * pulse);
            }
        }

        private void PlaceTracer(Transform tracer, Vector2 origin, float2 point, float height, double now, bool forming)
        {
            float2 from = origin;
            float travel = math.distance(from, point) / _weapon.BoltSpeed;
            float t = travel > 1e-4f ? (float)math.saturate((now - _firedAt.Value) / travel) : 1f;
            bool show = forming && t < 1f;
            if (tracer.gameObject.activeSelf != show) tracer.gameObject.SetActive(show);
            if (!show) return;
            float2 p = math.lerp(from, point, t);
            tracer.position = new Vector3(p.x, height, p.y);
        }

        private float2 Here() => new float2(transform.position.x, transform.position.z);
    }
}
