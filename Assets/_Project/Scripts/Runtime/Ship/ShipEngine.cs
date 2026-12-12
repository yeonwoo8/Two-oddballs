using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Level;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 우주선 보석 엔진 (두 사람 공용). 행성마다 한 칸, 그 행성 보석을 넣어 채운다 (<see cref="EngineSettings.GemsPerPlanet"/> = 100%).
    /// 넣기: 소유자(<see cref="PlayerEngineFeeder"/>)는 "시작/멈춤"만 보내고, 서버가 누른 시각부터 초당 개수로 계산해
    /// 인벤토리에서 빼 게이지에 더한다 (<see cref="EngineFeedRules"/>). 가득 차거나 보석이 떨어지거나 자리를 뜨면 서버가 끊는다.
    /// 세션 동안 상주하는 Ship 씬에 하나. 팀 공용 상태라 정적 접근(<see cref="Current"/>)을 둔다 (공명 게이지와 같은 방식).
    /// 실행: 게이지·넣기 서버, 읽기(엔진 표시·HUD) 모두.
    /// </summary>
    public sealed class ShipEngine : NetworkBehaviour
    {
        [SerializeField] private EngineSettings _settings;
        [SerializeField] private ItemCatalog _catalog;
        [Tooltip("보석이 날아 들어가는 투입구")]
        [SerializeField] private Transform _hopper;

        private struct Feeder
        {
            public PlayerEngineFeeder Player;
            public double StartTime;
            public int Fed;
        }

        private readonly NetworkList<int> _gauges = new NetworkList<int>();
        private readonly NetworkVariable<int> _planetIndex = new NetworkVariable<int>();
        private readonly List<Feeder> _feeders = new List<Feeder>(2);

        /// <summary>지금 세션의 엔진 (없으면 null).</summary>
        public static ShipEngine Current { get; private set; }

        /// <summary>엔진이 생기거나 사라짐. 실행: 모두, 로컬.</summary>
        public static event Action<ShipEngine> CurrentChanged;

        /// <summary>어느 칸이든 게이지가 바뀜. 실행: 모두, 로컬.</summary>
        public event Action GaugeChanged;

        /// <summary>보석이 들어감 (넣은 플레이어의 clientId, 개수). 날아가는 연출용. 실행: 모두, 로컬.</summary>
        public event Action<ulong, int> Fed;

        public EngineSettings Settings => _settings;
        public Transform Hopper => _hopper;
        public int Required => _settings.GemsPerPlanet;
        public int PlanetIndex => _planetIndex.Value;
        public PlanetData CurrentPlanet => _settings.GetPlanet(_planetIndex.Value);
        /// <summary>다음 행성 (마지막이면 null).</summary>
        public PlanetData NextPlanet => _settings.GetPlanet(_planetIndex.Value + 1);
        public int GaugeCount => _gauges.Count;
        public int GaugeOf(int planetIndex) => planetIndex >= 0 && planetIndex < _gauges.Count ? _gauges[planetIndex] : 0;
        public int CurrentGauge => GaugeOf(_planetIndex.Value);
        public bool IsCurrentFull => EngineFeedRules.IsFull(CurrentGauge, Required);

        /// <summary>지금 행성 보석의 아이템 번호 (없으면 -1).</summary>
        public int CurrentGemId => CurrentPlanet != null && CurrentPlanet.GemItem != null ? _catalog.IdOf(CurrentPlanet.GemItem) : -1;

        /// <summary>다음 행성에 도착: 넣는 칸을 하나 넘긴다 (<see cref="PlanetTravel"/>이 부른다). 실행: 서버.</summary>
        public void ServerAdvancePlanet()
        {
            if (IsServer && NextPlanet != null) _planetIndex.Value++;
        }

        /// <summary>이 플레이어가 살아서 엔진 앞에 있나. 실행: 서버.</summary>
        public bool ServerIsInReach(PlayerAvatar player)
        {
            if (player.Location.Place != PlayerPlace.InShip || player.Health.IsDead) return false;
            float r = _settings.ServerRange;
            return DistanceSqXZ(player.transform.position) <= r * r;
        }

        /// <summary>XZ 거리 제곱 (엔진 중심부터).</summary>
        public float DistanceSqXZ(Vector3 position)
        {
            Vector3 d = position - transform.position;
            return d.x * d.x + d.z * d.z;
        }

        private void Awake() => enabled = false; // 서버에서 넣는 사람이 있을 때만 Update

        public override void OnNetworkSpawn()
        {
            Current = this;
            _gauges.OnListChanged += HandleGaugesChanged;
            _planetIndex.OnValueChanged += HandlePlanetChanged;
            if (IsServer && _gauges.Count == 0)
                for (int i = 0; i < _settings.PlanetCount; i++) _gauges.Add(0);
            CurrentChanged?.Invoke(this);
        }

        public override void OnNetworkDespawn()
        {
            _gauges.OnListChanged -= HandleGaugesChanged;
            _planetIndex.OnValueChanged -= HandlePlanetChanged;
            _feeders.Clear();
            enabled = false;
            if (Current != this) return;
            Current = null;
            CurrentChanged?.Invoke(null);
        }

        /// <summary>넣기 시작. 거부하면 false (우주선 밖·멀리·가득·보석 없음). 실행: 서버.</summary>
        public bool ServerTryStartFeed(PlayerEngineFeeder feeder)
        {
            if (!IsServer || !CanFeed(feeder)) return false;
            ServerStopFeed(feeder);
            _feeders.Add(new Feeder { Player = feeder, StartTime = NetworkManager.ServerTime.Time, Fed = 0 });
            enabled = true;
            return true;
        }

        /// <summary>넣기 멈춤 (손을 뗌). 실행: 서버.</summary>
        public void ServerStopFeed(PlayerEngineFeeder feeder)
        {
            for (int i = _feeders.Count - 1; i >= 0; i--)
                if (_feeders[i].Player == feeder) _feeders.RemoveAt(i);
            if (_feeders.Count == 0) enabled = false;
        }

        // 서버: 자격 확인 (매 프레임도 같은 확인)
        private bool CanFeed(PlayerEngineFeeder feeder)
        {
            if (feeder == null || !feeder.IsSpawned) return false;
            PlayerAvatar a = feeder.Avatar;
            if (!ServerIsInReach(a)) return false;
            int gemId = CurrentGemId;
            return gemId >= 0 && !IsCurrentFull && a.Inventory.ServerCount(gemId) > 0;
        }

        // 서버: 누르고 있는 사람마다 "지금까지 들어갔어야 할 만큼"을 채운다
        private void Update()
        {
            double now = NetworkManager.ServerTime.Time;
            int gemId = CurrentGemId;
            for (int i = _feeders.Count - 1; i >= 0; i--)
            {
                Feeder f = _feeders[i];
                if (!CanFeed(f.Player))
                {
                    EndFeeder(i);
                    continue;
                }

                int due = EngineFeedRules.DueSince(f.StartTime, now, _settings.GemsPerSecond) - f.Fed;
                if (due <= 0) continue;
                PlayerInventory inventory = f.Player.Avatar.Inventory;
                int put = EngineFeedRules.Accept(due, inventory.ServerCount(gemId), CurrentGauge, Required);
                if (put <= 0 || !inventory.ServerRemove(gemId, put))
                {
                    EndFeeder(i);
                    continue;
                }

                _gauges[_planetIndex.Value] = CurrentGauge + put;
                f.Fed += put;
                _feeders[i] = f;
                FedRpc(f.Player.OwnerClientId, put);
            }
            if (_feeders.Count == 0) enabled = false;
        }

        private void EndFeeder(int index)
        {
            PlayerEngineFeeder p = _feeders[index].Player;
            _feeders.RemoveAt(index);
            if (p != null && p.IsSpawned) p.ServerFeedEnded();
        }

        // 모두: 날아가는 연출만
        [Rpc(SendTo.Everyone)]
        private void FedRpc(ulong clientId, int count) => Fed?.Invoke(clientId, count);

        private void HandleGaugesChanged(NetworkListEvent<int> change) => GaugeChanged?.Invoke();
        private void HandlePlanetChanged(int previous, int current) => GaugeChanged?.Invoke();
    }
}
