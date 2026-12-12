using System;
using Game.Level;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 다음 행성으로 이동하는 진행 상태. 출발 승인 → 카운트다운 → 행성 교체 → 도착을 서버가 정하고 단계만 동기화한다.
    /// 씬을 바꾸는 일은 하지 않는다: <see cref="ServerPlanetRequested"/>로 부탁하고 <see cref="ServerPlanetReady"/>로 끝났다고 듣는다.
    /// 세션 동안 상주하는 Ship 씬에 하나 (<see cref="ShipEngine"/>과 같은 방식의 정적 접근).
    /// 실행: 판정·진행 서버, 읽기(문·HUD) 모두.
    /// </summary>
    public sealed class PlanetTravel : NetworkBehaviour
    {
        private readonly NetworkVariable<TravelPhase> _phase = new NetworkVariable<TravelPhase>();
        private readonly NetworkVariable<double> _launchAt = new NetworkVariable<double>();

        private double _flyingSince;
        private bool _planetReady;

        /// <summary>지금 세션의 이동 상태 (없으면 null).</summary>
        public static PlanetTravel Current { get; private set; }

        /// <summary>단계가 바뀜 (세션이 끝나면 Idle). 실행: 모두, 로컬.</summary>
        public static event Action<TravelPhase> PhaseChanged;

        /// <summary>이 행성으로 씬을 바꿔 달라. 실행: 서버.</summary>
        public static event Action<PlanetData> ServerPlanetRequested;

        public TravelPhase Phase => _phase.Value;
        public bool IsDoorLocked => TravelRules.IsDoorLocked(_phase.Value);

        /// <summary>출발까지 남은 초 (카운트다운 중에만 의미). 실행: 모두.</summary>
        public int SecondsLeft => TravelRules.SecondsLeft(_launchAt.Value, NetworkManager.ServerTime.Time);

        /// <summary>출발까지 남은 시간 (초, 음수 없음). 화면 덮기용. 실행: 모두.</summary>
        public float TimeLeft => Mathf.Max(0f, (float)(_launchAt.Value - NetworkManager.ServerTime.Time));

        private void Awake() => enabled = false; // 서버에서 이동 중일 때만 Update

        public override void OnNetworkSpawn()
        {
            Current = this;
            _phase.OnValueChanged += HandlePhaseChanged;
            PhaseChanged?.Invoke(_phase.Value); // 이동 중에 들어온 클라도 지금 단계부터
        }

        public override void OnNetworkDespawn()
        {
            _phase.OnValueChanged -= HandlePhaseChanged;
            enabled = false;
            if (Current != this) return;
            Current = null;
            PhaseChanged?.Invoke(TravelPhase.Idle);
        }

        /// <summary>지금 출발할 수 있는 상태인가. 실행: 모두 (HUD 안내, 할당 없음).</summary>
        public LaunchResult CheckLaunch()
        {
            ShipEngine engine = ShipEngine.Current;
            if (engine == null) return LaunchResult.NotAtEngine;
            int onPlanet = 0;
            var all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Location.Place == PlayerPlace.OnPlanet) onPlanet++;
            return TravelRules.Check(_phase.Value, engine.PlanetIndex, engine.Settings.PlanetCount, engine.IsCurrentFull, all.Count, onPlanet);
        }

        /// <summary>출발 요청 처리. 실행: 서버.</summary>
        public LaunchResult ServerTryLaunch(PlayerAvatar player)
        {
            if (!IsServer) return LaunchResult.NotAtEngine;
            ShipEngine engine = ShipEngine.Current;
            LaunchResult result = engine != null && engine.ServerIsInReach(player) ? CheckLaunch() : LaunchResult.NotAtEngine;
            if (result != LaunchResult.Ok)
            {
                Debug.Log($"[PlanetTravel] client {player.OwnerClientId} 출발 거부: {result}");
                return result;
            }

            _launchAt.Value = NetworkManager.ServerTime.Time + engine.Settings.CountdownSeconds;
            _phase.Value = TravelPhase.Countdown;
            enabled = true;
            return result;
        }

        /// <summary>새 행성이 모든 클라이언트에서 준비됨. 실행: 서버.</summary>
        public void ServerPlanetReady()
        {
            if (IsServer && _phase.Value == TravelPhase.Flying) _planetReady = true;
        }

        // 서버
        private void Update()
        {
            double now = NetworkManager.ServerTime.Time;
            ShipEngine engine = ShipEngine.Current;
            if (_phase.Value == TravelPhase.Countdown)
            {
                if (now < _launchAt.Value) return;
                _planetReady = false;
                _flyingSince = now;
                _phase.Value = TravelPhase.Flying;
                ServerPlanetRequested?.Invoke(engine.NextPlanet);
            }
            else if (TravelRules.CanArrive(_planetReady, _flyingSince, now, engine.Settings.MinFlySeconds))
            {
                engine.ServerAdvancePlanet(); // 엔진 칸을 먼저 넘기고 문을 연다
                _phase.Value = TravelPhase.Idle;
                enabled = false;
            }
        }

        private void HandlePhaseChanged(TravelPhase previous, TravelPhase current) => PhaseChanged?.Invoke(current);
    }
}
