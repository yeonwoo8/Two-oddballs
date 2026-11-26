using System.Linq;
using Game.Level;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests.EditMode
{
    /// <summary>레벨 검증: 우주선 내부(Ship 씬)의 첫 스폰 위치.</summary>
    public class ShipSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Ship.unity";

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
        public void Scene_IsInBuildSettings() => LevelAssert.InBuildSettings(ScenePath);

        [Test]
        public void SpawnPoints_AtLeastTwo_AndApart() => LevelAssert.AtLeastApart(Points(), 2);

        [Test]
        public void SpawnPoints_OnFloor_AndNotInsideWalls()
        {
            foreach (Transform point in Points()) LevelAssert.StandableAt(point);
        }

        [Test]
        public void Interior_DoesNotOverlapPlanetArea()
        {
            // 행성 씬과 같은 공간에 겹치면 서로 화면에 보이거나 부딪힌다
            foreach (Transform point in Points())
                Assert.Greater(Mathf.Abs(point.position.y), 100f, $"{point.name}가 행성 지면 근처에 있음");
        }

        private Transform[] Points() =>
            LevelAssert.FindInScene<SpawnPoint>(_scene).Select(p => p.transform).ToArray();
    }
}
