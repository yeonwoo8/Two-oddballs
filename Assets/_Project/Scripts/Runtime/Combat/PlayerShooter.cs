using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Combat
{
    /// <summary>
    /// 사격: 행성에 있을 때 왼쪽 버튼을 누르고 있으면 조준(<see cref="PlayerAim"/>) 방향으로 연사한다 (우주선 안에서는 상호작용).
    /// 몸도 같은 조준 방향을 보므로(<see cref="FacingRule"/>) 탄은 항상 캐릭터 앞에서 나간다.
    /// 발사 위치는 외형의 총구 뼈가 아니라 게임 데이터(<see cref="WeaponData"/>)로 정한다 (결정성).
    ///
    /// 네트워크: 탄은 네트워크 오브젝트가 아니다. 발사 이벤트(번호, 원점, 방향, 발사 시각)만 보낸다.
    ///   소유자: 내 화면에 바로 예측 탄 → 서버에 발사 요청
    ///   서버: 검증(<see cref="FireRules"/>) → 승인하면 다른 클라에 알림 / 거부하면 소유자가 예측 탄을 지움
    ///   관찰자: 늦게 받은 만큼 틱을 앞당겨 시작 (결정적 시뮬레이션이라 쏜 쪽과 같은 궤적)
    /// 실행: 입력·예측은 소유자, 검증은 서버, 관찰 탄은 소유자·서버를 뺀 클라.
    /// </summary>
    [RequireComponent(typeof(PlayerLocation), typeof(PlayerAim), typeof(PlayerFusionAim))]
    public sealed class PlayerShooter : NetworkBehaviour
    {
        [SerializeField] private WeaponData _weapon;
        [SerializeField] private CombatNetSettings _netSettings;
        [Tooltip("주 행동 버튼 (Player/Attack, 왼쪽 클릭)")]
        [SerializeField] private InputActionReference _fireAction;
        [Tooltip("쏠 때 화면 반동 (소유자 화면만). 비워 두면 반동 없음")]
        [SerializeField] private Unity.Cinemachine.CinemachineImpulseSource _recoil;

        private PlayerLocation _location;
        private PlayerAim _aim;
        private IFireBlocker[] _fireBlockers;
        private PlayerFusionAim _fusionAim;
        private PlayerSkin _skin;
        private bool _botControlled;
        private bool _botFiring;
        // 새로 누른 좌클릭: 연사 간격 때문에 그 프레임에 못 쏴도 다음 발사까지 기억한다 (융합은 새 클릭으로만)
        private bool _freshPress;
        private float2 _botDirection;
        private BoltParams _params;
        private FireLimits _limits;
        private HeatParams _heatParams;

        // 소유자
        private float _nextFireTime;
        private double _lastFireTime = double.NegativeInfinity; // 직전 발사에 적은 서버 시각 (거부돼도 남는다)
        private bool _waitForRelease;
        private PlayerPlace _lastPlace;
        private ushort _nextShotId;
        private HeatState _heat;        // 과열 예측 (내 화면에서 바로 막고 보여 주기)

        // 서버
        private double _lastAcceptedFireTime = double.NegativeInfinity;
        private HeatState _serverHeat;  // 과열 판정 (호스트는 소유자이자 서버라 _heat과 따로 둔다)
        private readonly ulong[] _observerExcludes = new ulong[2];

        private void Awake()
        {
            _location = GetComponent<PlayerLocation>();
            _aim = GetComponent<PlayerAim>();
            _fireBlockers = GetComponents<IFireBlocker>();
            _fusionAim = GetComponent<PlayerFusionAim>();
            _skin = GetComponent<PlayerSkin>();
            enabled = false; // 입력은 소유자만
        }

        public override void OnNetworkSpawn()
        {
            // 서버(검증)와 관찰자(남의 탄)도 수치가 필요하다
            _params = _weapon.ToParams();
            _limits = _netSettings.ToLimits();
            _heatParams = _weapon.ToHeatParams();
            if (!IsOwner) return;

            _fireAction.action.Enable();
            _lastPlace = _location.Place;
            enabled = true;
        }

        public override void OnNetworkDespawn() => enabled = false;

        /// <summary>과열 수치 (UI의 눈금 등).</summary>
        public HeatParams HeatParams => _heatParams;

        /// <summary>소유자: 지금 내 열 (0~최대). UI용.</summary>
        public float CurrentHeat => HeatRules.HeatAt(_heat, NetworkManager.ServerTime.Time, _heatParams);

        /// <summary>소유자: 과열로 잠겨 있나. UI용.</summary>
        public bool IsOverheated => HeatRules.IsLocked(_heat, NetworkManager.ServerTime.Time);

        /// <summary>
        /// 테스트 봇 전용: 좌클릭·커서 대신 이 값으로 쏜다. 이후 예측·서버 검증·명중 경로는 사람이 쏠 때와 같다.
        /// 실행: 소유자 (<see cref="Game.Net.DebugFusionPartnerBot"/>, 에디터 전용).
        /// </summary>
        public void DebugSetBotFire(bool firing, float2 direction)
        {
            _botControlled = true;
            if (firing && !_botFiring) _freshPress = true; // 사람의 새 클릭과 같게 (융합은 새 클릭으로만)
            _botFiring = firing;
            if (firing) _botDirection = math.normalizesafe(direction);
        }

        /// <summary>테스트 봇이 손을 뗀다: 다시 사람 입력으로. 실행: 소유자.</summary>
        public void DebugReleaseBot() => _botControlled = _botFiring = false;

        private void Update()
        {
            // 문을 누른 클릭이 착륙 직후 사격으로 이어지지 않게, 장소가 바뀌면 버튼을 한 번 뗄 때까지 쏘지 않는다
            PlayerPlace place = _location.Place;
            if (place != _lastPlace)
            {
                _lastPlace = place;
                _waitForRelease = true;
            }

            bool pressed = _botControlled ? _botFiring : _fireAction.action.IsPressed();
            if (!_botControlled && _fireAction.action.WasPressedThisFrame()) _freshPress = true;
            if (!pressed)
            {
                _waitForRelease = false;
                _freshPress = false;
                return;
            }
            if (_waitForRelease) return;
            if (place != PlayerPlace.OnPlanet) return; // 우주선 안: 같은 버튼이 상호작용
            if (IsFireBlocked()) return; // 광맥 캐는 중 등
            if (Time.time < _nextFireTime) return;
            double fireTime = FireRules.StampFireTime(
                NetworkManager.ServerTime.Time, _lastFireTime, _weapon.FireInterval, _netSettings.MaxClockRewindSeconds);
            if (!HeatRules.CanFire(_heat, fireTime)) return; // 과열: 60까지 식을 때까지 못 쏨
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            float2 direction = _botDirection;
            if (!_botControlled && !_aim.TryGetDirection(out direction)) return;
            // 커서로 머리를 가리켰으면 그 몬스터 번호를 싣는다 (그 몬스터를 맞히면 헤드샷, 판정은 서버 시뮬레이션)
            ulong headTarget = !_botControlled && _aim.HoverZone == AimZone.Head ? _aim.HoverTargetId : 0UL;

            _nextFireTime = Time.time + _weapon.FireInterval;
            _lastFireTime = fireTime;
            ushort shotId = _nextShotId++;
            Vector3 p = transform.position;
            float2 origin = new float2(p.x, p.z) + direction * _weapon.MuzzleDistance;
            // 서버도 같은 발사 시각으로 같은 계산을 한다 (열은 보내지 않는다)
            HeatRules.OnFire(ref _heat, fireTime, _heatParams);

            // 예측: 서버 답을 기다리지 않고 바로 (호스트면 이 탄이 곧 서버의 정답)
            // 우클릭 조준 중이면 융합 시도: 성공 여부는 서버가 정한다. 예측은 일반 탄으로 하고, 융합이 되면 서버가 이 탄을 지운다
            BoltRequests.Spawn(new BoltSpawn(OwnerClientId, shotId, origin, direction, MuzzleAboveGround(p), _params, 0,
                _weapon.Damage, _skin.EnergyColor, _skin.SkinIndex, headTarget, _weapon.HeadshotDamage));
            // 반동: 조준 반대쪽으로 살짝 (로컬 연출, 내 카메라만)
            if (_recoil != null) _recoil.GenerateImpulseWithVelocity(new Vector3(-direction.x, 0f, -direction.y) * _weapon.RecoilForce);
            // 융합은 승인이 뜬 뒤 "새로 누른" 좌클릭으로만: 누르고 있던 연사는 계속 일반 탄 (무심코 게이지를 날리지 않게)
            uint approvalId = _freshPress ? _fusionAim.ApprovalIdForFire() : 0u;
            _freshPress = false;
            FireServerRpc(shotId, origin, direction, fireTime, approvalId, headTarget);
        }

        // 땅에서 잰 총구 높이 (기둥 위면 기둥만큼 더 높다). 실행: 모두
        private float MuzzleAboveGround(Vector3 feet) => PlanetGround.HeightAbove(feet) + _weapon.MuzzleHeight;

        // 이 화면에 보이는 총구. 남의 몸은 보간 때문에 조금 과거 위치라 탄의 실제 원점과 다르다 (그림 전용). 실행: 쏜 사람이 아닌 쪽
        private float2 ShownMuzzle(float2 direction)
        {
            Vector3 p = transform.position;
            return new float2(p.x, p.z) + direction * _weapon.MuzzleDistance;
        }

        // 소유자: 사격을 막는 행동 중인가 (캐싱한 배열, 할당 없음)
        private bool IsFireBlocked()
        {
            foreach (IFireBlocker blocker in _fireBlockers)
                if (blocker.BlocksFire) return true;
            return false;
        }

        // 서버: 발사 검증 후 다른 클라에 알린다
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void FireServerRpc(ushort shotId, Vector2 origin, Vector2 direction, double fireTime, uint fusionApprovalId, ulong headTarget)
        {
            var request = new FireRequest(origin, direction, fireTime);
            double now = NetworkManager.ServerTime.Time;
            Vector3 p = transform.position;
            FireRejectReason reason = FireRules.Validate(
                request, _location.Place, new float2(p.x, p.z), _lastAcceptedFireTime,
                _weapon.FireInterval, _weapon.MuzzleDistance, now, _limits);
            // 과열: 소유자와 같은 발사 시각·같은 식으로 다시 계산 (정상 클라는 미리 막으므로 여기서 걸리면 조작·버전 차이)
            if (reason == FireRejectReason.None && !HeatRules.CanFire(_serverHeat, fireTime)) reason = FireRejectReason.Overheated;
            if (reason != FireRejectReason.None)
            {
                Debug.Log($"[PlayerShooter] client {OwnerClientId} 발사 #{shotId} 거부: {reason}");
                RejectFireRpc(shotId);
                return;
            }

            _lastAcceptedFireTime = fireTime;
            headTarget = ServerValidHeadTarget(headTarget, request.Origin);
            HeatRules.OnFire(ref _serverHeat, fireTime, _heatParams);
            float2 unitDirection = math.normalize(request.Direction);

            // 승인 번호가 실려 오면 융합 시도 (판단은 FusionCoordinator 한 곳, 같은 번호는 한 번만).
            // 성공하면 이 탄은 합체 구체가 된다 → 쏜 사람의 예측 탄을 지우고 다른 클라에는 알리지 않는다
            FusionCoordinator coordinator = FusionCoordinator.Current;
            if (fusionApprovalId != 0 && coordinator != null && coordinator.ServerTryConsume(fusionApprovalId, _fusionAim))
            {
                RejectFireRpc(shotId);
                return;
            }

            // 클라가 쏜 탄: 서버(호스트) 화면이 곧 서버 시뮬레이션. 호스트가 쏜 탄은 이미 예측 탄으로 있다.
            if (!IsOwner)
                BoltRequests.Spawn(new BoltSpawn(OwnerClientId, shotId, request.Origin, unitDirection, MuzzleAboveGround(p),
                    _params, FireRules.CatchUpTicks(now, fireTime, _limits.MaxCatchUpSeconds), _weapon.Damage, _skin.EnergyColor, _skin.SkinIndex,
                    headTarget, _weapon.HeadshotDamage, ShownMuzzle(unitDirection)));

            // 쏜 사람과 서버를 뺀 모두에게 (2인 게임에서 호스트가 쏘면 클라 1명, 클라가 쏘면 아무도 없음)
            _observerExcludes[0] = OwnerClientId;
            _observerExcludes[1] = NetworkManager.ServerClientId;
            ObserveFireRpc(shotId, request.Origin, unitDirection, fireTime, RpcTarget.Not(_observerExcludes, RpcTargetUse.Temp));
        }

        /// <summary>서버: 과열을 0으로 (사망 시). 소유자 예측도 함께 지운다.</summary>
        public void ServerResetHeat()
        {
            if (!IsServer) return;
            HeatRules.Reset(ref _serverHeat);
            ResetHeatOwnerRpc();
        }

        // 소유자: 과열 예측을 지운다
        [Rpc(SendTo.Owner)]
        private void ResetHeatOwnerRpc() => HeatRules.Reset(ref _heat);

        // 서버: 머리를 노렸다는 몬스터가 실제로 살아 있고 사거리 안인지. 아니면 일반 탄으로 (발사 자체는 허용).
        // "머리를 가리켰다"는 주장 자체는 믿는다 — 이동을 소유자 권한으로 둔 것과 같은 판단(친구 2인 협동).
        private ulong ServerValidHeadTarget(ulong headTarget, float2 origin)
        {
            if (headTarget == 0) return 0;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(headTarget, out NetworkObject obj)) return 0;
            if (!obj.TryGetComponent(out Enemy enemy) || !enemy.IsBoltTargetActive) return 0;
            float reach = _weapon.Range + enemy.BoltTargetRadius;
            return math.distancesq(enemy.BoltTargetPosition, origin) <= reach * reach ? headTarget : 0UL;
        }

        // 소유자: 서버가 거부했거나 융합으로 바뀐 예측 탄을 지운다
        [Rpc(SendTo.Owner)]
        private void RejectFireRpc(ushort shotId) => BoltRequests.Remove(OwnerClientId, shotId);

        // 관찰자: 남의 탄. 늦게 받은 만큼 앞당겨 시작한다.
        [Rpc(SendTo.SpecifiedInParams)]
        private void ObserveFireRpc(ushort shotId, Vector2 origin, Vector2 direction, double fireTime, RpcParams rpcParams)
        {
            int catchUp = FireRules.CatchUpTicks(NetworkManager.ServerTime.Time, fireTime, _limits.MaxCatchUpSeconds);
            BoltRequests.Spawn(new BoltSpawn(OwnerClientId, shotId, origin, direction,
                MuzzleAboveGround(transform.position), _params, catchUp, _weapon.Damage, _skin.EnergyColor, _skin.SkinIndex,
                visualOrigin: ShownMuzzle(direction)));
        }
    }
}
