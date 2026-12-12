using System;
using Game.Player;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 몬스터의 예고 후 근접 공격. 규칙은 <see cref="EnemyAttackRules"/>(순수 C#), 여기서는 대상 확인·피해·알림만.
    ///   서버: 범위 안에 살아 있는 행성 위 플레이어가 있으면 예고 시작 → 0.5초 뒤 그 순간 범위 안의 플레이어 모두에게 피해 한 번.
    ///   모두: 예고·치기 알림을 받아 연출(<see cref="EnemyAnimationDriver"/>: 예고 시각에 맞춘 공격 동작)만 한다.
    /// 몸이 닿아 있어도 피해는 치는 순간에만 들어간다. 예고 중에는 <see cref="EnemyMover"/>가 멈춘다.
    /// 실행: 판정 서버, 연출 모두.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public sealed class EnemyAttack : NetworkBehaviour
    {
        private Enemy _enemy;
        private EnemyCharge _charge; // 돌진하는 몬스터만
        private EnemyAttackParams _params;
        private EnemyAttackState _state;

        /// <summary>예고 시작 (치는 서버 시각). 실행: 모두, 로컬 연출.</summary>
        public event Action<double> WindupStarted;

        /// <summary>쳤음. 실행: 모두, 로컬 연출.</summary>
        public event Action Struck;

        /// <summary>서버: 지금 예고 중인가 (이동을 멈춘다).</summary>
        public bool IsWindingUp => _state.Phase == AttackPhase.Windup;

        private void Awake()
        {
            _enemy = GetComponent<Enemy>();
            _charge = GetComponent<EnemyCharge>();
            enabled = false;
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _params = _enemy.Data.ToAttackParams();
            _state = default;
            enabled = true;
        }

        public override void OnNetworkDespawn() => enabled = false;

        // 서버
        private void Update()
        {
            if (_charge != null && _charge.IsBusy) return; // 돌진 준비는 예고 중이 아닐 때만 시작하므로 치다 마는 일은 없다
            double now = NetworkManager.ServerTime.Time;
            float2 here = new float2(transform.position.x, transform.position.z);
            PlayerAvatar nearest = FindNearestInRange(here);

            switch (EnemyAttackRules.Tick(ref _state, now, nearest != null, _params))
            {
                case AttackEvent.WindupStarted:
                    FaceTowards(nearest.transform.position);
                    WindupRpc(_state.PhaseEndsAt);
                    break;
                case AttackEvent.Strike:
                    ServerStrike(here);
                    break;
            }
        }

        // 행성 위에 살아 있는 플레이어 중 범위 안 가장 가까운 사람 (플레이어는 2명뿐, 할당 없음)
        private PlayerAvatar FindNearestInRange(float2 here)
        {
            PlayerAvatar best = null;
            float bestSq = _params.Range * _params.Range;
            var all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
            {
                PlayerAvatar p = all[i];
                if (!IsHittable(p)) continue;
                float d = math.distancesq(here, new float2(p.transform.position.x, p.transform.position.z));
                if (d > bestSq) continue;
                bestSq = d;
                best = p;
            }
            return best;
        }

        // 치는 순간 범위 안의 플레이어 모두에게 한 번 (예고 중 빠져나갔으면 안 맞음)
        private void ServerStrike(float2 here)
        {
            StrikeRpc();
            var all = PlayerAvatar.All;
            for (int i = all.Count - 1; i >= 0; i--) // 맞아서 죽으면 우주선으로 옮겨질 뿐 목록은 그대로지만, 뒤에서부터 안전하게
            {
                PlayerAvatar p = all[i];
                if (!IsHittable(p)) continue;
                Vector3 pos = p.transform.position;
                if (!EnemyAttackRules.InRange(here, new float2(pos.x, pos.z), _params.Range)) continue;
                p.Health.ServerApplyDamage(new DamageInfo(_params.Damage, DamageInfo.NoPlayerSource, pos));
            }
        }

        /// <summary>몬스터가 때릴 수 있는 플레이어인가 (행성 위, 살아 있음). 실행: 서버.</summary>
        public static bool IsHittable(PlayerAvatar p) =>
            p.Location.Place == PlayerPlace.OnPlanet && p.Health != null && !p.Health.IsDead;

        private void FaceTowards(Vector3 target)
        {
            Vector3 d = target - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d);
        }

        [Rpc(SendTo.Everyone)]
        private void WindupRpc(double strikeServerTime) => WindupStarted?.Invoke(strikeServerTime);

        [Rpc(SendTo.Everyone)]
        private void StrikeRpc() => Struck?.Invoke();
    }
}
