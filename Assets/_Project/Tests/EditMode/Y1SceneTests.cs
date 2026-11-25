using System.Linq;
using Game.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// 레벨 검증: Y1 씬을 고치다가 스폰·경계·빌드 설정을 망가뜨리지 않았는지 확인한다.
    /// 씬은 additive로 열고 끝나면 닫아, 지금 열려 있는 씬을 건드리지 않는다.
    /// </summary>
    public class Y1SceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Y1.unity";
        private const string PlanetPath = "Assets/_Project/Data/Planets/Y1.asset";
        private const float PlayerRadius = 0.4f;
        private const float PlayerHeight = 1.8f;
        private const float GroundRadius = 30f;

        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true);
        }

        [Test]
        public void Scene_IsInBuildSettings_AndMatchesPlanetData()
        {
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.path == ScenePath && s.enabled), "Y1이 빌드 목록에 없음");

            var planet = AssetDatabase.LoadAssetAtPath<PlanetData>(PlanetPath);
            Assert.IsNotNull(planet);
            Assert.AreEqual(_scene.name, planet.SceneName, "PlanetData의 씬 이름과 실제 씬 이름이 다름");
        }

        [Test]
        public void SpawnPoints_AtLeastTwo_AndApart()
        {
            SpawnPoint[] spawns = FindInScene<SpawnPoint>();

            Assert.GreaterOrEqual(spawns.Length, 2);
            for (int i = 0; i < spawns.Length; i++)
            for (int j = i + 1; j < spawns.Length; j++)
            {
                float d = Vector3.Distance(spawns[i].transform.position, spawns[j].transform.position);
                Assert.Greater(d, PlayerRadius * 3f, $"{spawns[i].name}와 {spawns[j].name}가 너무 가까움");
            }
        }

        [Test]
        public void SpawnPoints_OnGround_AndNotInsideObstacles()
        {
            int blockerMask = GameLayers.PlayerBlockerMask;
            foreach (SpawnPoint spawn in FindInScene<SpawnPoint>())
            {
                Vector3 p = spawn.transform.position;

                Assert.IsTrue(Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 3f, ~blockerMask),
                    $"{spawn.name} 아래에 바닥이 없음");
                Assert.Less(Mathf.Abs(hit.point.y - p.y), 0.3f, $"{spawn.name}가 바닥에서 떠 있거나 묻힘");

                Vector3 bottom = p + Vector3.up * (PlayerRadius + 0.05f);
                Vector3 top = p + Vector3.up * (PlayerHeight - PlayerRadius);
                Assert.IsFalse(Physics.CheckCapsule(bottom, top, PlayerRadius, ~blockerMask),
                    $"{spawn.name}가 장애물과 겹침");
            }
        }

        [Test]
        public void Boundary_SurroundsGround_WithoutGaps()
        {
            int mask = GameLayers.PlayerBlockerMask;
            Vector3 center = Vector3.up * 1f;

            for (int deg = 0; deg < 360; deg += 2)
            {
                Vector3 dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                Assert.IsTrue(Physics.Raycast(center, dir, out RaycastHit hit, GroundRadius + 5f, mask),
                    $"{deg}° 방향에 경계 틈이 있음");
                Assert.Greater(hit.distance, GroundRadius - 1.5f, $"{deg}° 방향 경계가 바닥 안쪽으로 너무 들어옴");
            }
        }

        [Test]
        public void Boundary_BlocksOnlyPlayerLayer()
        {
            int blocker = LayerMask.NameToLayer(GameLayers.PlayerBlocker);
            int player = LayerMask.NameToLayer(GameLayers.Player);

            Assert.AreNotEqual(-1, blocker);
            Assert.AreNotEqual(-1, player);
            Assert.IsFalse(Physics.GetIgnoreLayerCollision(blocker, player), "경계가 플레이어를 막지 않음");
            Assert.IsTrue(Physics.GetIgnoreLayerCollision(blocker, 0), "경계가 Default 레이어까지 막음");
        }

        private T[] FindInScene<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<T>(true)).ToArray();
    }
}
