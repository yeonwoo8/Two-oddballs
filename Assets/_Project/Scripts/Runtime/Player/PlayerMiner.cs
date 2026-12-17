using Game.Combat;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Player
{
    /// <summary>
    /// 광맥 손채굴 (E 누르고 있기). 소유자는 범위 안 가장 가까운 광맥에 "캐기 시작/멈춤"만 보내고, 서버(<see cref="Vein"/>)가 검증·진행한다.
    /// 캐는 동안은 제자리(이동 속도 0)·사격 불가. 이동 키를 누르거나 E를 떼면 바로 멈춘다 (손을 놓으면 바로 쏠 수 있게).
    /// 서버가 끊으면(범위 밖·사망·완료) 소유자에게 알려 상태를 맞춘다.
    /// 실행: 입력·이동/사격 막기 소유자, 판정 서버.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar))]
    public sealed class PlayerMiner : NetworkBehaviour, IMoveSpeedModifier, IFireBlocker
    {
        private const float MoveCancelThreshold = 0.2f;

        [Tooltip("채굴 버튼 (Player/Interact, E)")]
        [SerializeField] private InputActionReference _mineAction;
        [Tooltip("이동 입력 (Player/Move). 누르면 채굴을 멈춘다")]
        [SerializeField] private InputActionReference _moveAction;

        private bool _localMining;      // 소유자: 지금 캐는 중으로 보나 (요청을 보낸 순간부터)
        private Vein _localVein;
        private Vein _serverVein;        // 서버: 이 플레이어가 캐는 광맥
        private PlayerRoller _roller;

        public PlayerAvatar Avatar { get; private set; }

        /// <summary>소유자: 캐는 중 (HUD·연출용).</summary>
        public bool IsMining => _localMining;

        /// <summary>소유자: 캐고 있는 광맥 (없으면 null).</summary>
        public Vein MiningVein => _localMining ? _localVein : null;

        public float SpeedMultiplier => _localMining ? 0f : 1f;
        public bool BlocksFire => _localMining;

        private void Awake()
        {
            Avatar = GetComponent<PlayerAvatar>();
            _roller = GetComponent<PlayerRoller>();
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;
            _mineAction.action.Enable();
            _moveAction.action.Enable();
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            enabled = false;
            if (IsServer && _serverVein != null) _serverVein.ServerRemoveMiner(this);
        }

        // 소유자
        private void Update()
        {
            bool holding = _mineAction.action.IsPressed();
            bool moving = _moveAction.action.ReadValue<Vector2>().sqrMagnitude > MoveCancelThreshold * MoveCancelThreshold;
            bool rolling = _roller != null && _roller.IsRolling; // 채굴 중 Space: 손을 놓고 구른다

            if (_localMining)
            {
                bool lost = _localVein == null || !_localVein.IsSpawned || _localVein.IsCompleted;
                if (!holding || moving || rolling || lost) StopLocal();
                return;
            }

            // 새로 누른 순간에만 시작 (누른 채 다가가도 시작하지 않게: E는 줍기와 같이 쓴다)
            if (!_mineAction.action.WasPressedThisFrame() || moving || rolling) return;
            if (Avatar.Location.Place != PlayerPlace.OnPlanet || Avatar.Health.IsDead) return;
            Vein vein = FindVeinInRange();
            if (vein == null) return;
            _localMining = true;
            _localVein = vein;
            StartMiningRpc(vein.NetworkObject);
        }

        /// <summary>범위 안에서 가장 가까운, 아직 안 캔 광맥 (없으면 null. 광맥은 몇 개뿐). 실행: 소유자 (입력·HUD 안내).</summary>
        public Vein FindVeinInRange()
        {
            Vein best = null;
            float bestSq = float.MaxValue;
            Vector3 me = transform.position;
            foreach (Vein v in Vein.Active)
            {
                if (v.IsCompleted) continue;
                float sq = v.DistanceSqXZ(me);
                float r = v.Settings.Range;
                if (sq > r * r || sq >= bestSq) continue;
                bestSq = sq;
                best = v;
            }
            return best;
        }

        private void StopLocal()
        {
            _localMining = false;
            _localVein = null;
            StopMiningRpc();
        }

        /// <summary>캐기 시작. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void StartMiningRpc(NetworkObjectReference veinRef)
        {
            if (!veinRef.TryGet(out NetworkObject obj) || !obj.TryGetComponent(out Vein vein)) { MiningEndedRpc(); return; }
            if (_serverVein != null && _serverVein != vein) _serverVein.ServerRemoveMiner(this);
            if (vein.ServerTryAddMiner(this)) _serverVein = vein;
            else MiningEndedRpc(); // 거부: 소유자 상태를 되돌린다
        }

        /// <summary>캐기 멈춤. 실행: 소유자 → 서버.</summary>
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void StopMiningRpc()
        {
            if (_serverVein == null) return;
            Vein v = _serverVein;
            _serverVein = null;
            v.ServerRemoveMiner(this);
        }

        /// <summary>서버가 끊음 (범위 밖·사망·완료). 실행: 서버.</summary>
        public void ServerMiningEnded(Vein vein)
        {
            if (_serverVein != vein) return;
            _serverVein = null;
            MiningEndedRpc();
        }

        // 소유자: 서버가 끊었다 → 이동·사격을 다시 풀어 준다 (E를 계속 누르고 있어도 새로 눌러야 다시 시작)
        [Rpc(SendTo.Owner)]
        private void MiningEndedRpc()
        {
            _localMining = false;
            _localVein = null;
        }
    }
}
