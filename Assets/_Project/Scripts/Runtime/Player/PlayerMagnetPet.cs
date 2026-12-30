using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// 자석펫의 자동 줍기. 펫 보유는 <see cref="PlayerUnlocks"/>가 이미 동기화하므로 여기서 보내는 값은 없다 (그래서 NetworkBehaviour가 아니다).
    /// 거리는 펫이 아니라 주인 위치로 잰다 → 펫 모습(<see cref="MagnetPetView"/>)은 각자 화면에서 달라도 된다.
    /// 실행: 줍기 서버, 보유 여부 모두.
    /// </summary>
    [RequireComponent(typeof(PlayerAvatar), typeof(PlayerInventory), typeof(PlayerUnlocks))]
    public sealed class PlayerMagnetPet : MonoBehaviour
    {
        private static readonly List<PlayerMagnetPet> _all = new List<PlayerMagnetPet>();

        [SerializeField] private MagnetPetSettings _settings;

        private PlayerAvatar _avatar;
        private PlayerInventory _inventory;
        private PlayerUnlocks _unlocks;
        private double _nextAt;

        /// <summary>펫을 가졌나. 실행: 모두.</summary>
        public bool Owned => _unlocks.Has(PlayerUnlock.MagnetPet);

        /// <summary>펫 모습이 떠 있나 (<see cref="MagnetPetView"/>가 정한다). 그러면 주운 뭉치는 펫이 나른다. 실행: 모두, 표시용.</summary>
        public bool IsShown { get; set; }

        private void Awake()
        {
            _avatar = GetComponent<PlayerAvatar>();
            _inventory = GetComponent<PlayerInventory>();
            _unlocks = GetComponent<PlayerUnlocks>();
        }

        private void OnEnable() => _all.Add(this);
        private void OnDisable() => _all.Remove(this);

        // 서버: 간격마다 가장 가까운 뭉치 하나
        private void Update()
        {
            if (!_avatar.IsSpawned || !_avatar.IsServer || !Owned) return;
            double now = _avatar.NetworkManager.ServerTime.Time;
            if (now < _nextAt) return;
            _nextAt = now + _settings.Interval;
            ServerCollectNearest(now);
        }

        private void ServerCollectNearest(double now)
        {
            if (!IsWorking) return;
            Pickup best = null;
            float bestSq = float.MaxValue;
            var pickups = Pickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                if (!CanTake(pickups[i], now, out float distanceSq) || distanceSq >= bestSq) continue;
                if (IsCloserToOther(pickups[i], now, distanceSq)) continue;
                best = pickups[i];
                bestSq = distanceSq;
            }
            if (best == null) return;

            int added = _inventory.ServerAdd(best.ItemId, best.Count); // 가방에 못 들어간 만큼은 바닥에 남는다
            best.ServerTake(added, _avatar, byPet: true);
        }

        private bool IsWorking => Owned && _avatar.Location.Place == PlayerPlace.OnPlanet && !_avatar.Health.IsDead;

        private bool CanTake(Pickup p, double now, out float distanceSq)
        {
            Vector3 d = p.transform.position - transform.position;
            distanceSq = d.x * d.x + d.z * d.z;
            if (p.Place != PlayerPlace.OnPlanet || p.Count <= 0 || !MagnetRules.InRange(distanceSq, _settings.Radius)) return false;
            ItemData item = p.Item;
            if (item == null || !MagnetRules.CanCollect(item.PetCollects, p.ServerWasDroppedBy(_avatar), p.ServerAge(now), _settings.SettleSeconds)) return false;
            return item.CarryLimit == 0 || _inventory.ServerCount(p.ItemId) < item.CarryLimit;
        }

        // 동료의 펫도 주울 수 있고 더 가까우면 양보한다. 동료 가방이 가득하면 양보하지 않는다
        private bool IsCloserToOther(Pickup p, double now, float mySq)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                PlayerMagnetPet other = _all[i];
                if (other == this || !other._avatar.IsSpawned || !other.IsWorking || !other.CanTake(p, now, out float otherSq)) continue;
                if (!MagnetRules.IsMine(mySq, _avatar.OwnerClientId, otherSq, other._avatar.OwnerClientId)) return true;
            }
            return false;
        }
    }
}
