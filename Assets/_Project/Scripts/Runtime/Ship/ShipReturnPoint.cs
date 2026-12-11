using System.Collections.Generic;
using Game.Player;
using TMPro;
using UnityEngine;

namespace Game.Ship
{
    /// <summary>
    /// 행성에 내려앉은 우주선의 문 앞. 여기서 E를 누르면 우주선 안으로 돌아간다 (<see cref="PlayerReturner"/>).
    /// 행성 씬마다 하나 둔다. 판정은 하지 않고 위치·거리만 제공하고, 내 캐릭터가 범위 안이면 "E: Return"을 보여 준다.
    /// 실행: 위치는 서버·소유자가 읽음, 안내 문구는 모두(로컬).
    /// </summary>
    public sealed class ShipReturnPoint : MonoBehaviour
    {
        private static readonly List<ShipReturnPoint> _active = new List<ShipReturnPoint>();

        [SerializeField] private ReturnSettings _settings;
        [Tooltip("범위 안이면 보이는 안내 (화면을 향함)")]
        [SerializeField] private TMP_Text _prompt;

        private Camera _camera;
        private PlayerAvatar _local;

        /// <summary>지금 로드된 귀환 지점 (행성 하나에 보통 하나).</summary>
        public static IReadOnlyList<ShipReturnPoint> Active => _active;

        public ReturnSettings Settings => _settings;

        /// <summary>XZ 거리 제곱.</summary>
        public float DistanceSqXZ(Vector3 position)
        {
            Vector3 d = position - transform.position;
            return d.x * d.x + d.z * d.z;
        }

        /// <summary>위치에서 가장 가까운 귀환 지점 (없으면 null). 실행: 서버·소유자.</summary>
        public static ShipReturnPoint Nearest(Vector3 position, out float distanceSq)
        {
            ShipReturnPoint best = null;
            distanceSq = float.MaxValue;
            for (int i = 0; i < _active.Count; i++)
            {
                float d = _active[i].DistanceSqXZ(position);
                if (d >= distanceSq) continue;
                distanceSq = d;
                best = _active[i];
            }
            return best;
        }

        private void OnEnable()
        {
            _active.Add(this);
            if (_prompt != null) _prompt.gameObject.SetActive(false);
        }

        private void OnDisable() => _active.Remove(this);

        // 모두: 내 캐릭터가 범위 안이면 안내
        private void LateUpdate()
        {
            if (_prompt == null) return;
            if (_local == null) _local = FindLocal();
            PlayerAvatar me = _local;
            float range = _settings.Range;
            bool show = me != null && me.Location.Place == PlayerPlace.OnPlanet && !me.Health.IsDead
                        && DistanceSqXZ(me.transform.position) <= range * range;
            if (_prompt.gameObject.activeSelf != show) _prompt.gameObject.SetActive(show);
            if (!show) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null) _prompt.transform.rotation = _camera.transform.rotation;
        }

        // 로컬 캐릭터는 한 번 찾아 둔다 (스폰 전엔 null → 다음 프레임 다시)
        private static PlayerAvatar FindLocal()
        {
            var all = PlayerAvatar.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].IsOwner) return all[i];
            return null;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (_settings == null) return;
            Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, _settings.Range);
        }
#endif
    }
}
