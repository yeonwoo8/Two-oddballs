using System.Linq;
using Game.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests.EditMode
{
    /// <summary>레벨 검증 테스트 공용 검사. 플레이어 크기는 Player 프리팹의 CharacterController와 맞춘다.</summary>
    internal static class LevelAssert
    {
        public const float PlayerRadius = 0.4f;
        public const float PlayerHeight = 1.8f;

        public static T[] FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<T>(true)).ToArray();

        public static void InBuildSettings(string scenePath) =>
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == scenePath && s.enabled), $"{scenePath}가 빌드 목록에 없음");

        /// <summary>지점이 count개 이상이고 서로 떨어져 있다.</summary>
        public static void AtLeastApart(Transform[] points, int count)
        {
            Assert.GreaterOrEqual(points.Length, count);
            for (int i = 0; i < points.Length; i++)
            for (int j = i + 1; j < points.Length; j++)
                Assert.Greater(Vector3.Distance(points[i].position, points[j].position), PlayerRadius * 3f,
                    $"{points[i].name}와 {points[j].name}가 너무 가까움");
        }

        /// <summary>플레이어가 이 지점에 서면 바닥 위에 서 있고 아무것과도 겹치지 않는다.</summary>
        public static void StandableAt(Transform point)
        {
            int solid = ~GameLayers.PlayerBlockerMask;
            Vector3 p = point.position;

            Assert.IsTrue(Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 3f, solid),
                $"{point.name} 아래에 바닥이 없음");
            Assert.Less(Mathf.Abs(hit.point.y - p.y), 0.3f, $"{point.name}가 바닥에서 떠 있거나 묻힘");

            Vector3 bottom = p + Vector3.up * (PlayerRadius + 0.05f);
            Vector3 top = p + Vector3.up * (PlayerHeight - PlayerRadius);
            Assert.IsFalse(Physics.CheckCapsule(bottom, top, PlayerRadius, solid), $"{point.name}가 무언가와 겹침");
        }
    }
}
