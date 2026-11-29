using Game.Combat;
using Game.Player;
using Unity.Mathematics;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 동료가 화면 밖에 있으면 가장자리에 방향 표시를 띄운다 (<see cref="ScreenEdgeIndicator"/>).
    /// 줌 인 조준 중에는 동료가 화면 밖으로 잘 나가는데, 융합은 동료 조준선과 맞춰야 하므로 방향을 알아야 한다.
    /// 둘 다 행성에 있을 때만 (우주선과 행성은 수백 m 떨어져 있어 의미 없음).
    /// 실행: 각자 로컬.
    /// </summary>
    public sealed class TeammateIndicator : MonoBehaviour
    {
        [SerializeField] private RectTransform _arrow;
        [Tooltip("화면 가장자리에서 띄우는 거리 (픽셀)")]
        [SerializeField, Min(0f)] private float _margin = 48f;
        [Tooltip("동료가 조준 중이면 이 배율로 커진다")]
        [SerializeField, Min(1f)] private float _aimingScale = 1.4f;

        private Camera _camera;

        private void Awake() => _arrow.gameObject.SetActive(false);

        private void LateUpdate()
        {
            bool show = TryFindTeammate(out PlayerFusionAim me, out PlayerFusionAim mate) && Place(mate);
            if (_arrow.gameObject.activeSelf != show) _arrow.gameObject.SetActive(show);
        }

        private bool Place(PlayerFusionAim mate)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return false;

            Vector3 screen = _camera.WorldToScreenPoint(mate.transform.position + Vector3.up);
            if (!ScreenEdgeIndicator.TryPlace(new float2(screen.x, screen.y), screen.z < 0f,
                    new float2(Screen.width, Screen.height), _margin, out float2 edge, out float angle))
                return false;

            _arrow.position = new Vector3(edge.x, edge.y, 0f);
            _arrow.rotation = Quaternion.Euler(0f, 0f, math.degrees(angle));
            _arrow.localScale = Vector3.one * (mate.IsAiming ? _aimingScale : 1f);
            return true;
        }

        // 2인 게임: 내가 아닌 플레이어 하나. 둘 다 행성에 있어야 한다
        private static bool TryFindTeammate(out PlayerFusionAim me, out PlayerFusionAim mate)
        {
            me = null;
            mate = null;
            foreach (PlayerFusionAim p in PlayerFusionAim.All)
            {
                if (p.IsOwner) me = p;
                else mate = p;
            }
            return me != null && mate != null
                && me.Location.Place == PlayerPlace.OnPlanet && mate.Location.Place == PlayerPlace.OnPlanet;
        }
    }
}
