using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// 커서로 노릴 수 있는 부위 하나 (머리·몸통). Hitbox 레이어의 트리거 콜라이더에 붙인다 → 이동·물리에는 영향 없음.
    /// 아트가 들어오면 이 오브젝트를 해당 뼈 밑으로 옮기면 애니메이션을 따라간다. 주인은 부모의 표적(<see cref="IBoltTarget"/>).
    /// 탄 명중은 여전히 결정적 XZ 시뮬레이션이 정한다 — 히트박스는 "무엇을 노렸나"만 정한다.
    /// 실행: 각자 로컬 (조준은 소유자가 쓴다).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Hitbox : MonoBehaviour
    {
        private static readonly Dictionary<Collider, Hitbox> _byCollider = new Dictionary<Collider, Hitbox>();

        [SerializeField] private AimZone _zone = AimZone.Body;

        private Collider _collider;

        public AimZone Zone => _zone;

        /// <summary>이 부위의 주인 (부모의 몬스터).</summary>
        public IBoltTarget Owner { get; private set; }

        /// <summary>광선이 닿은 콜라이더의 히트박스 (매 프레임 GetComponent 대신 등록표에서 찾는다).</summary>
        public static bool TryGet(Collider collider, out Hitbox hitbox) => _byCollider.TryGetValue(collider, out hitbox);

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            Owner = GetComponentInParent<IBoltTarget>();
        }

        private void OnEnable() => _byCollider[_collider] = this;

        private void OnDisable() => _byCollider.Remove(_collider);
    }
}
