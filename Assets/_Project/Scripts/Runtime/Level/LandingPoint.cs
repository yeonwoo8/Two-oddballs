using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 행성 착륙 지점. 우주선 문으로 나가면 서버가 이 중 빈 곳으로 보낸다.
    /// (<see cref="SpawnPoint"/>는 우주선 안 첫 스폰 위치)
    /// 실행: 데이터 (서버가 읽는다).
    /// </summary>
    public sealed class LandingPoint : MonoBehaviour
    {
#if UNITY_EDITOR
        private static readonly Color GizmoColor = new Color(1f, 0.75f, 0.4f, 0.8f);

        private void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            Vector3 p = transform.position;
            Gizmos.DrawWireCube(p + Vector3.up * 0.9f, new Vector3(0.9f, 1.8f, 0.9f));
            Gizmos.DrawLine(p + Vector3.up * 0.9f, p + Vector3.up * 0.9f + transform.forward);
        }
#endif
    }
}
