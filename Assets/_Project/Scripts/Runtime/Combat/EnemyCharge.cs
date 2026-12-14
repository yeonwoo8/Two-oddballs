using System;
using System.Collections.Generic;
using Game.Level;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 등껍질 몬스터의 돌진. 규칙은 <see cref="ChargeRules"/>(순수 C#), 여기서는 대상 고르기·부딪힘·알림만.
    ///   서버: 거리와 길이 맞으면 준비(방향 고정) → 돌진. 플레이어는 한 번씩 치고 지나가고, 광맥에 닿으면
    ///         손채굴과 같은 <see cref="Vein.ServerTryComplete"/>로 완료시키고 기절한다. 준비 중 등에서 반응이 터지면 끊긴다.
    ///   모두: 준비·기절·끝 알림을 받아 예고와 동작만 그린다 (<see cref="EnemyChargeView"/>). 위치는 NetworkTransform.
    /// 바쁜 동안 <see cref="EnemyMover"/>와 <see cref="EnemyAttack"/>은 쉰다.
    /// 실행: 판정 서버, 이벤트 모두.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyCharge : NetworkBehaviour
    {
        private const float WallReachFactor = 1.5f; // 부푼 상자의 모서리까지는 반지름의 √2배

        [SerializeField] private EnemyChargeData _data;

        private Enemy _enemy;
        private EnemyAttack _attack;
        private ChargeParams _params;
        private ChargeState _state;
        private ObstacleField _field = ObstacleField.Empty;
        private float _travelled;
        private readonly List<PlayerAvatar> _alreadyHit = new List<PlayerAvatar>(2);

        /// <summary>준비 시작 (경로, 출발하는 서버 시각). 실행: 모두, 로컬 연출.</summary>
        public event Action<ChargePath, double> WindupStarted;

        /// <summary>기절 (풀리는 서버 시각). 실행: 모두, 로컬 연출.</summary>
        public event Action<double> Stunned;

        /// <summary>박지 않고 돌진이 끝남. 실행: 모두, 로컬 연출.</summary>
        public event Action Ended;

        /// <summary>서버: 준비·돌진·기절 중 (걷기와 근접 공격을 멈춘다).</summary>
        public bool IsBusy => _state.Phase != ChargePhase.Ready;

        /// <summary>서버: 지금 단계 (확인용).</summary>
        public ChargePhase Phase => _state.Phase;

        public EnemyChargeData Data => _data;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _attack = GetComponent<EnemyAttack>();
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _params = _data.ToParams();
            _state = new ChargeState { ReadyAt = NetworkManager.ServerTime.Time + _data.FirstDelay };
            _field = ObstacleFieldBuilder.Build(gameObject.scene); // 탄과 같은 장애물 목록 (스폰 때 한 번)
            _enemy.ServerReacted += HandleReacted;
            enabled = true;
        }

        public override void OnNetworkDespawn()
        {
            if (IsServer) _enemy.ServerReacted -= HandleReacted;
            enabled = false;
        }

        // 서버
        private void Update()
        {
            double now = NetworkManager.ServerTime.Time;
            switch (_state.Phase)
            {
                case ChargePhase.Ready:
                    if (now >= _state.ReadyAt) TryStart(now);
                    return;
                case ChargePhase.Charging:
                    Advance(now);
                    return;
            }
            if (ChargeRules.Tick(ref _state, now, _params) != ChargeEvent.ChargeStarted) return;
            _travelled = 0f;
            _alreadyHit.Clear();
            Advance(now);
        }

        // 가장 가까운 플레이어 쪽으로 길이 트여 있으면 방향을 굳힌다
        private void TryStart(double now)
        {
            if (_attack != null && _attack.IsWindingUp) return;
            float2 here = Here();
            PlayerAvatar target = Nearest(here, out float distance);
            if (target == null || distance < 1e-3f) return;

            float2 direction = (XZ(target.transform.position) - here) / distance;
            float walkRadius = PlanetGround.Current != null ? PlanetGround.Current.Surface.WalkRadius : float.MaxValue;
            ChargePath path = ChargeRules.PlanPath(here, direction, _enemy.Data.Radius, _field, walkRadius, _params);
            if (!ChargeRules.CanStart(_state, now, distance, path.Length, _params)) return;

            ChargeRules.StartWindup(ref _state, now, path, _params);
            _enemy.ServerClearReactionCooldown(); // 직전에 반응이 터졌어도 끊을 기회가 늘 있게
            transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y));
            WindupRpc(path.Origin, path.Direction, path.Length, path.EndsAtWall, _state.PhaseEndsAt);
        }

        // 지난 프레임 위치 → 지금 위치를 쓸어서 본다 (빨라도, 프레임이 끊겨도 건너뛰지 않게)
        private void Advance(double now)
        {
            float travel = ChargeRules.TravelAt(_state, now, _params);
            float2 from = _state.Path.PointAt(_travelled);
            float2 to = _state.Path.PointAt(travel);

            Vein vein = FirstVeinOnPath(from, to, out float t);
            if (vein != null)
            {
                travel = math.lerp(_travelled, travel, t);
                to = _state.Path.PointAt(travel);
            }
            HitPlayers(from, to);

            _travelled = travel;
            transform.position = PlanetGround.PointAbove(to, 0f);

            if (vein != null)
            {
                vein.ServerTryComplete(VeinCompletion.Charge);
                Finish(now, crashed: true);
            }
            else if (travel >= _state.Path.Length)
            {
                if (_state.Path.EndsAtWall) BreakWall(to);
                Finish(now, _state.Path.EndsAtWall);
            }
        }

        // 박은 자리의 겉조각이 떨어진다 (모양만, 충돌은 그대로). 경로는 몸 반지름만큼 부푼 상자에서 끝나므로 벽까지는 그 거리 안
        private void BreakWall(float2 at)
        {
            if (WallDamage.Current != null) WallDamage.Current.ServerHit(at, _enemy.Data.Radius * WallReachFactor);
        }

        private void Finish(double now, bool crashed)
        {
            ChargeRules.EndCharge(ref _state, now, crashed, _params);
            if (crashed) StunnedRpc(_state.PhaseEndsAt);
            else EndedRpc();
        }

        // 등에서 반응이 터짐
        private void HandleReacted(bool fromBack)
        {
            if (!ChargeRules.TryInterrupt(ref _state, NetworkManager.ServerTime.Time, fromBack, _params)) return;
            Debug.Log("[EnemyCharge] 등 반응으로 돌진 준비가 끊김");
            StunnedRpc(_state.PhaseEndsAt);
        }

        private Vein FirstVeinOnPath(float2 from, float2 to, out float first)
        {
            first = float.MaxValue;
            Vein best = null;
            float radius = _enemy.Data.Radius + _data.VeinRadius;
            IReadOnlyList<Vein> veins = Vein.Active;
            for (int i = 0; i < veins.Count; i++)
            {
                if (veins[i].IsCompleted) continue;
                if (!ChargeRules.SweepCircle(from, to, XZ(veins[i].transform.position), radius, out float t) || t >= first) continue;
                first = t;
                best = veins[i];
            }
            return best;
        }

        // 한 번의 돌진에 한 사람은 한 번만 맞는다
        private void HitPlayers(float2 from, float2 to)
        {
            float radius = _enemy.Data.Radius + _data.PlayerRadius;
            IReadOnlyList<PlayerAvatar> all = PlayerAvatar.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                PlayerAvatar p = all[i];
                if (!EnemyAttack.IsHittable(p) || _alreadyHit.Contains(p)) continue;
                Vector3 at = p.transform.position;
                if (!ChargeRules.SweepCircle(from, to, XZ(at), radius, out _)) continue;
                _alreadyHit.Add(p);
                p.Health.ServerApplyDamage(new DamageInfo(_data.Damage, DamageInfo.NoPlayerSource, at));
            }
        }

        private static PlayerAvatar Nearest(float2 here, out float distance)
        {
            PlayerAvatar best = null;
            distance = float.MaxValue;
            IReadOnlyList<PlayerAvatar> all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (!EnemyAttack.IsHittable(all[i])) continue;
                float d = math.distance(here, XZ(all[i].transform.position));
                if (d >= distance) continue;
                distance = d;
                best = all[i];
            }
            return best;
        }

        private float2 Here() => XZ(transform.position);
        private static float2 XZ(Vector3 v) => new float2(v.x, v.z);

        [Rpc(SendTo.Everyone)]
        private void WindupRpc(Vector2 origin, Vector2 direction, float length, bool endsAtWall, double chargeAt) =>
            WindupStarted?.Invoke(new ChargePath(origin, direction, length, endsAtWall), chargeAt);

        [Rpc(SendTo.Everyone)]
        private void StunnedRpc(double until) => Stunned?.Invoke(until);

        [Rpc(SendTo.Everyone)]
        private void EndedRpc() => Ended?.Invoke();
    }
}
