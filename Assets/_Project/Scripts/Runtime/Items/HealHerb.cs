using System.Collections.Generic;
using Game.Player;
using Unity.Netcode;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 행성에 자란 회복초 하나 (행성 씬에 배치, 둘이 함께 쓰는 자원). 다시 자라는 시각 하나만 동기화한다
    /// → 쓸 때 한 번만 보내고, 늦게 들어온 사람도 같은 상태를 본다. 규칙은 <see cref="HerbRules"/>.
    /// 실행: 판정 서버, 상태 읽기 모두.
    /// </summary>
    public sealed class HealHerb : NetworkBehaviour
    {
        private static readonly List<HealHerb> _active = new List<HealHerb>();

        /// <summary>이 컴퓨터에 스폰된 회복초들 (소유자가 E로 가까운 것을 찾는다).</summary>
        public static IReadOnlyList<HealHerb> Active => _active;

        [SerializeField] private HerbSettings _settings;

        private readonly NetworkVariable<double> _regrowAt = new NetworkVariable<double>();

        public HerbSettings Settings => _settings;

        /// <summary>지금 쓸 수 있게 자라 있나. 실행: 모두.</summary>
        public bool IsGrown => IsSpawned && HerbRules.IsGrown(_regrowAt.Value, NetworkManager.ServerTime.Time);

        public override void OnNetworkSpawn() => _active.Add(this);
        public override void OnNetworkDespawn() => _active.Remove(this);

        /// <summary>이 사람이 지금 쓸 수 있나 (자람, 행성 위, 살아 있음, 체력이 덜 참, 거리). 실행: 소유자(안내·입력), 서버(여유를 더해 판정).</summary>
        public bool CanUse(PlayerAvatar who, float tolerance = 0f)
        {
            if (!IsGrown || who.Location.Place != PlayerPlace.OnPlanet) return false;
            if (who.Health.IsDead || who.Health.Current >= who.Health.Max) return false;
            float reach = _settings.Range + tolerance;
            return DistanceSqXZ(who.transform.position) <= reach * reach;
        }

        /// <summary>쓴다. 먼저 도착한 요청만 성공한다. 반환: 회복한 양 (못 썼으면 0, 회복초도 그대로). 실행: 서버.</summary>
        public int ServerUse(PlayerAvatar who)
        {
            if (!IsServer || !CanUse(who, _settings.ServerTolerance)) return 0;
            int healed = who.Health.ServerHeal(_settings.HealAmount);
            if (healed > 0) _regrowAt.Value = HerbRules.RegrowAt(NetworkManager.ServerTime.Time, _settings.RegrowSeconds);
            return healed;
        }

        /// <summary>XZ 거리 제곱.</summary>
        public float DistanceSqXZ(Vector3 position)
        {
            Vector3 d = position - transform.position;
            return d.x * d.x + d.z * d.z;
        }
    }
}
