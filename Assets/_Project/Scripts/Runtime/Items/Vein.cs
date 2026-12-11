using System;
using System.Collections.Generic;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>광맥을 완료시킨 원인 (보상은 같다).</summary>
    public enum VeinCompletion : byte
    {
        HandMining,
        Charge, // 6번: 등껍질 몬스터 돌진
    }

    /// <summary>광맥 상태 (네트워크 동기화용, <see cref="VeinState"/>와 같은 값).</summary>
    public struct VeinSync : INetworkSerializeByMemcpy, IEquatable<VeinSync>
    {
        public float Progress;
        public double Since;
        public int Miners;
        public bool Completed;
        public double RespawnAt;

        public VeinState ToState() => new VeinState { Progress = Progress, Since = Since, Miners = Miners, Completed = Completed, RespawnAt = RespawnAt };

        public static VeinSync From(in VeinState s) => new VeinSync
            { Progress = s.Progress, Since = s.Since, Miners = s.Miners, Completed = s.Completed, RespawnAt = s.RespawnAt };

        public bool Equals(VeinSync o) => Progress == o.Progress && Since == o.Since && Miners == o.Miners && Completed == o.Completed && RespawnAt == o.RespawnAt;
        public override bool Equals(object obj) => obj is VeinSync o && Equals(o);
        public override int GetHashCode() => Since.GetHashCode() ^ Miners;
    }

    /// <summary>
    /// Y1 광맥 하나 (행성 씬에 배치). 규칙은 <see cref="VeinMiningRules"/>: 서버가 채굴자 목록을 들고 매 프레임 검증하고,
    /// 채굴자 수가 바뀔 때만 상태를 동기화한다 (진행 막대는 각자 같은 식으로 계산).
    /// 완료는 <see cref="ServerTryComplete"/> 하나로 (손채굴·돌진 공통, 한 번만): 보석 뭉치를 떨군다 → 캔 사람이 없는 돌진 완료와 보상 방식이 같다.
    /// 실행: 채굴자·완료·다시 생김 서버, 상태 읽기 모두.
    /// </summary>
    public sealed class Vein : NetworkBehaviour
    {
        private const int MaxMiners = 2;

        private static readonly List<Vein> _active = new List<Vein>();

        /// <summary>이 컴퓨터에 스폰된 광맥들 (소유자가 E로 가까운 광맥을 찾는다).</summary>
        public static IReadOnlyList<Vein> Active => _active;

        /// <summary>완료됨 (원인). 엘리트·통계 등 나중 용도. 실행: 서버.</summary>
        public event Action<Vein, VeinCompletion> ServerCompleted;

        /// <summary>완료됨 (보석이 튀어나오는 연출). 실행: 모두, 로컬.</summary>
        public event Action Completed;

        [SerializeField] private VeinSettings _settings;
        [SerializeField] private ItemCatalog _catalog;

        private readonly NetworkVariable<VeinSync> _sync = new NetworkVariable<VeinSync>();
        private readonly List<PlayerMiner> _miners = new List<PlayerMiner>(MaxMiners);
        private VeinState _server;
        private VeinParams _params;

        public VeinSettings Settings => _settings;

        /// <summary>지금 진행도 0~1 (표시용, 서버 시각 기준).</summary>
        public float Progress => VeinMiningRules.ProgressAt(_sync.Value.ToState(), NetworkManager.ServerTime.Time, _params);

        public bool IsCompleted => _sync.Value.Completed;
        public int MinerCount => _sync.Value.Miners;

        /// <summary>다시 생기는 서버 시각 (완료됐을 때만 의미, 나중에 재생성 타이머 표시용).</summary>
        public double RespawnAt => _sync.Value.RespawnAt;

        private void Awake()
        {
            _params = _settings.ToParams();
            enabled = false; // 서버에서만 Update
        }

        public override void OnNetworkSpawn()
        {
            _active.Add(this);
            _sync.OnValueChanged += HandleSyncChanged;
            if (!IsServer) return;
            _server = new VeinState { Since = NetworkManager.ServerTime.Time };
            _sync.Value = VeinSync.From(_server);
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            _active.Remove(this);
            _sync.OnValueChanged -= HandleSyncChanged;
            enabled = false;
        }

        /// <summary>XZ 거리 제곱 (소유자 범위 확인용).</summary>
        public float DistanceSqXZ(Vector3 position)
        {
            Vector3 d = position - transform.position;
            return d.x * d.x + d.z * d.z;
        }

        /// <summary>캐기 시작 요청 검증 후 채굴자로. 실행: 서버.</summary>
        public bool ServerTryAddMiner(PlayerMiner miner)
        {
            if (_server.Completed || _miners.Count >= MaxMiners || _miners.Contains(miner)) return false;
            if (!CanMine(miner.Avatar)) return false;
            _miners.Add(miner);
            ServerMinersChanged();
            return true;
        }

        /// <summary>채굴자에서 뺀다 (손 놓음 등). 실행: 서버.</summary>
        public void ServerRemoveMiner(PlayerMiner miner)
        {
            if (_miners.Remove(miner)) ServerMinersChanged();
        }

        /// <summary>
        /// 완료 (손채굴·돌진 공통). 이미 완료됐으면 false → 같은 틱에 두 번 와도 보상은 한 번. 실행: 서버.
        /// </summary>
        public bool ServerTryComplete(VeinCompletion source)
        {
            double now = NetworkManager.ServerTime.Time;
            if (!VeinMiningRules.TryComplete(ref _server, now, _params)) return false;

            for (int i = _miners.Count - 1; i >= 0; i--) _miners[i].ServerMiningEnded(this);
            _miners.Clear();
            _sync.Value = VeinSync.From(_server);

            PickupPool pool = PickupPool.Current;
            int itemId = _catalog.IdOf(_settings.RewardItem);
            if (pool != null && itemId >= 0) pool.ServerSpawn(itemId, _settings.RewardCount, transform.position);
            else Debug.LogError($"[Vein] {name}: 보상을 떨굴 수 없음 (풀 {pool != null}, 아이템 {itemId})", this);

            Debug.Log($"[Vein] {name} 완료 ({source}) → {_settings.RewardItem.DisplayName} x{_settings.RewardCount}, {_params.RespawnSeconds}초 뒤 다시 생김");
            ServerCompleted?.Invoke(this, source);
            return true;
        }

        // 서버: 채굴자 검증 → 다 캤나 → 다시 생기나
        private void Update()
        {
            double now = NetworkManager.ServerTime.Time;

            if (_server.Completed)
            {
                if (VeinMiningRules.TryRespawn(ref _server, now))
                {
                    _sync.Value = VeinSync.From(_server);
                    Debug.Log($"[Vein] {name} 다시 생김");
                }
                return;
            }

            bool changed = false;
            for (int i = _miners.Count - 1; i >= 0; i--)
            {
                PlayerMiner m = _miners[i];
                if (m != null && m.IsSpawned && CanMine(m.Avatar)) continue;
                _miners.RemoveAt(i);
                if (m != null) m.ServerMiningEnded(this);
                changed = true;
            }
            if (changed) ServerMinersChanged();

            if (VeinMiningRules.IsMinedOut(_server, now, _params)) ServerTryComplete(VeinCompletion.HandMining);
        }

        // 서버: 행성 위에 살아 있고 범위(+보간 여유) 안
        private bool CanMine(PlayerAvatar avatar)
        {
            if (avatar.Location.Place != PlayerPlace.OnPlanet || avatar.Health.IsDead) return false;
            float r = _settings.Range + _settings.ServerTolerance;
            return DistanceSqXZ(avatar.transform.position) <= r * r;
        }

        private void ServerMinersChanged()
        {
            VeinMiningRules.SetMiners(ref _server, NetworkManager.ServerTime.Time, _miners.Count, _params);
            _sync.Value = VeinSync.From(_server);
        }

        private void HandleSyncChanged(VeinSync previous, VeinSync current)
        {
            if (!previous.Completed && current.Completed) Completed?.Invoke();
        }
    }
}
