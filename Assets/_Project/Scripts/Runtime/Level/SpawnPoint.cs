using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// 플레이어 첫 스폰 위치 (우주선 안). 이름·태그 대신 이 컴포넌트로 찾는다. 위치와 바라보는 방향(forward)만 쓴다.
    /// 행성 착륙 위치는 <see cref="LandingPoint"/>.
    /// 실행: 데이터 (스폰은 서버가 읽는다).
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
#if UNITY_EDITOR
        private static readonly Color GizmoColor = new Color(0.4f, 1f, 0.6f, 0.8f);

        private void OnDrawGizmos()
        {
            Gizmos.color = GizmoColor;
            Vector3 p = transform.position;
            Gizmos.DrawWireSphere(p + Vector3.up * 0.9f, 0.45f);
            Gizmos.DrawLine(p + Vector3.up * 0.9f, p + Vector3.up * 0.9f + transform.forward);
        }
#endif
    }
}
