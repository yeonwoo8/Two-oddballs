using System.Collections.Generic;
using Game.Combat;
using Game.Player;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 땅이 파이면 그 위에 놓여 있던 것을 같이 내린다: 소품(풀·버섯·바위)과 바닥의 보석·골드 뭉치.
    /// 몬스터·탄·조준선은 매 프레임 땅 높이를 물으므로 필요 없다. 높이는 동기화하지 않고 각자 자기 땅에 맞춘다.
    /// 실행: 모두, 로컬. 파일 때만.
    /// </summary>
    public sealed class CraterSettle : MonoBehaviour
    {
        [SerializeField] private PlanetGround _ground;
        [Tooltip("종류별 묶음 아래에 소품이 하나씩 (정적 배칭이면 빌드에서 안 움직인다)")]
        [SerializeField] private Transform _props;

        private readonly List<Transform> _items = new List<Transform>();
        private readonly List<float> _original = new List<float>();

        private void Awake()
        {
            foreach (Transform kind in _props)
                foreach (Transform prop in kind)
                {
                    _items.Add(prop);
                    _original.Add(prop.position.y);
                }
            _ground.Dug += HandleDug;
        }

        private void OnDestroy() => _ground.Dug -= HandleDug;

        private void HandleDug(Crater crater)
        {
            float reach = crater.Radius * crater.Radius;
            for (int i = 0; i < _items.Count; i++)
            {
                Vector3 p = _items[i].position;
                var xz = new float2(p.x, p.z);
                if (math.distancesq(xz, crater.Center) > reach) continue;
                p.y = _original[i] - _ground.Craters.DepthAt(xz);
                _items[i].position = p;
            }

            IReadOnlyList<Pickup> pickups = Pickup.Active;
            for (int i = 0; i < pickups.Count; i++)
            {
                if (pickups[i].Place != PlayerPlace.OnPlanet) continue; // 우주선 안 뭉치는 XZ가 겹쳐도 그대로
                Vector3 p = pickups[i].transform.position;
                var xz = new float2(p.x, p.z);
                if (math.distancesq(xz, crater.Center) > reach) continue;
                p.y = _ground.GroundHeight(xz);
                pickups[i].transform.position = p;
            }
        }
    }
}
