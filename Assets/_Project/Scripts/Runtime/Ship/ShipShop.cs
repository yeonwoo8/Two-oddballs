using Game.Player;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 우주선 상점 키오스크: 위치와 판매 목록만 안다. 함께 쓰는 상태(재고 등)가 없어 네트워크 오브젝트가 아니다.
    /// 구매는 산 사람의 <see cref="PlayerShopper"/>가 처리한다. 상주하는 Ship 씬에 하나라 정적 접근을 둔다 (엔진과 같은 방식).
    /// 실행: 모두, 로컬 (거리 검증은 서버가 <see cref="ServerIsInReach"/>로).
    /// </summary>
    public sealed class ShipShop : MonoBehaviour
    {
        [SerializeField] private ShopData _data;

        /// <summary>지금 우주선의 상점 (없으면 null).</summary>
        public static ShipShop Current { get; private set; }

        public ShopData Data => _data;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>이 플레이어가 지금 상점을 쓸 수 있나 (자리·생존·거리, 행성 이동 중이 아님). 실행: 서버.</summary>
        public bool ServerIsInReach(PlayerAvatar player) => IsInReach(player, _data.ServerRange);

        /// <summary>같은 확인을 서버 여유 없이 (E 안내·화면 닫기). 실행: 소유자.</summary>
        public bool IsInReach(PlayerAvatar player) => IsInReach(player, _data.Range);

        private bool IsInReach(PlayerAvatar player, float range)
        {
            if (PlanetTravel.Current != null && PlanetTravel.Current.IsDoorLocked) return false; // 이동 카운트다운부터 닫는다
            if (player.Location.Place != PlayerPlace.InShip || player.Health.IsDead) return false;
            Vector3 d = player.transform.position - transform.position;
            return d.x * d.x + d.z * d.z <= range * range;
        }
    }
}
