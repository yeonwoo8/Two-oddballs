using System.Linq;
using Game.Level;
using Game.Ship;
using NUnit.Framework;
using UnityEditor;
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

        [Test]
        public void Door_LeavesSlideApart_WhenOpened()
        {
            var door = LevelAssert.FindInScene<ShipDoorSlide>(_scene).Single();
            var so = new SerializedObject(door);
            float openDistance = so.FindProperty("_openDistance").floatValue;
            var leavesProp = so.FindProperty("_leaves");
            Assert.AreEqual(2, leavesProp.arraySize, "문짝은 두 장");
            var a = (Transform)leavesProp.GetArrayElementAtIndex(0).objectReferenceValue;
            var b = (Transform)leavesProp.GetArrayElementAtIndex(1).objectReferenceValue;

            float closedGap = Vector3.Distance(a.position, b.position);
            try
            {
                door.SetOpenImmediate(true);
                float openGap = Vector3.Distance(a.position, b.position);
                // 두 장이 서로 반대쪽으로 밀려야 한다 (같은 쪽으로 밀리면 간격이 그대로)
                Assert.AreEqual(closedGap + openDistance * 2f, openGap, 0.01f, "문짝이 바깥쪽으로 열리지 않음");
            }
            finally
            {
                door.SetOpenImmediate(false);
            }
            Assert.AreEqual(closedGap, Vector3.Distance(a.position, b.position), 0.001f, "닫으면 제자리로 돌아와야 함");
        }

        [Test]
        public void WallFader_HasPieces_AndNoneMissing()
        {
            var fader = LevelAssert.FindInScene<ShipWallFader>(_scene).Single();
            var pieces = new SerializedObject(fader).FindProperty("_pieces");
            Assert.Greater(pieces.arraySize, 0);
            for (int i = 0; i < pieces.arraySize; i++)
                Assert.IsNotNull(pieces.GetArrayElementAtIndex(i).objectReferenceValue, $"_pieces[{i}]가 비어 있음");
        }

        private Transform[] Points() =>
            LevelAssert.FindInScene<SpawnPoint>(_scene).Select(p => p.transform).ToArray();
    }
}
