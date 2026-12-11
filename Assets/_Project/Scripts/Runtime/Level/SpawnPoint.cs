using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Level
{
    /// <summary>
    /// 플레이어 첫 스폰 위치 (우주선 안). 이름·태그 대신 이 컴포넌트로 찾는다. 위치와 바라보는 방향(forward)만 쓴다.
    /// 행성 착륙 위치는 <see cref="LandingPoint"/>.
    /// 실행: 데이터 (스폰은 서버가 읽는다).
    /// </summary>
    public sealed class SpawnPoint : MonoBehaviour
    {
        /// <summary>
        /// 씬의 스폰 지점 중 다른 사람이 서 있지 않은 곳 (없으면 첫 번째, 아예 없으면 null).
        /// 사망·귀환 때만 부르는 드문 이벤트라 목록 생성 허용. 실행: 서버.
        /// </summary>
        public static SpawnPoint PickFree(Scene scene, IReadOnlyList<float3> occupants, float occupiedRadius)
        {
            var points = new List<SpawnPoint>();
            foreach (GameObject root in scene.GetRootGameObjects())
                points.AddRange(root.GetComponentsInChildren<SpawnPoint>());
            if (points.Count == 0) return null;

            var positions = new List<float3>(points.Count);
            foreach (SpawnPoint p in points) positions.Add(p.transform.position);
            int index = SpawnPointPicker.PickIndex(positions, occupants, occupiedRadius);
            return points[index >= 0 ? index : 0];
        }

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
