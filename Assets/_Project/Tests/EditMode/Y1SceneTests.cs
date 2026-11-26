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
    /// 레벨 검증: Y1 씬을 고치다가 착륙 지점·경계·빌드 설정을 망가뜨리지 않았는지 확인한다.
    /// 씬은 additive로 열고 끝나면 닫아, 지금 열려 있는 씬을 건드리지 않는다.
    /// </summary>
    public class Y1SceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Y1.unity";
        private const string PlanetPath = "Assets/_Project/Data/Planets/Y1.asset";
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
            LevelAssert.InBuildSettings(ScenePath);

            var planet = AssetDatabase.LoadAssetAtPath<PlanetData>(PlanetPath);
            Assert.IsNotNull(planet);
            Assert.AreEqual(_scene.name, planet.SceneName, "PlanetData의 씬 이름과 실제 씬 이름이 다름");
        }

        [Test]
        public void LandingPoints_AtLeastTwo_AndApart()
        {
            LevelAssert.AtLeastApart(Points(), 2);
        }

        [Test]
        public void LandingPoints_OnGround_AndNotInsideObstacles()
        {
            foreach (Transform point in Points()) LevelAssert.StandableAt(point);
        }

        [Test]
        public void NoShipSpawnPoints_InPlanetScene()
        {
            Assert.IsEmpty(LevelAssert.FindInScene<SpawnPoint>(_scene), "첫 스폰은 우주선 안(Ship 씬)이어야 함");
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

        private Transform[] Points() =>
            LevelAssert.FindInScene<LandingPoint>(_scene).Select(p => p.transform).ToArray();
    }
}
