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
        public void Shop_IsOne_WithData_AndDoesNotOverlapEngine()
        {
            // 상점과 엔진 모두 E를 쓴다: 범위가 겹치면 한 번 눌러 둘 다 반응한다
            ShipShop shop = LevelAssert.FindInScene<ShipShop>(_scene).Single();
            ShipEngine engine = LevelAssert.FindInScene<ShipEngine>(_scene).Single();
            Assert.IsNotNull(shop.Data);
            Vector3 d = shop.transform.position - engine.transform.position;
            d.y = 0f;
            Assert.Greater(d.magnitude, shop.Data.Range + engine.Settings.Range);
        }

        [Test]
        public void ShopScreen_IsOne_AndWired()
        {
            var view = LevelAssert.FindInScene<Game.UI.ShopView>(_scene).Single();
            AssertWired(view, "_canvas", "_panel", "_rowParent", "_rowTemplate", "_goldText", "_message");
            AssertWired(view.GetComponentInChildren<Game.UI.ShopRowView>(true),
                "_icon", "_name", "_price", "_stock", "_button", "_buttonText", "_buttonGroup");
            AssertWired(LevelAssert.FindInScene<ShopPromptView>(_scene).Single(), "_prompt");
        }

        private static void AssertWired(Object target, params string[] fields)
        {
            var so = new SerializedObject(target);
            foreach (string field in fields) Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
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

        [Test]
        public void FusionCoordinator_OnePerSession_Networked()
        {
            // 융합 승인은 한 곳에서: 세션 동안 상주하는 Ship 씬에 하나
            var coordinators = LevelAssert.FindInScene<Game.Combat.FusionCoordinator>(_scene);
            Assert.AreEqual(1, coordinators.Length);
            Assert.IsNotNull(coordinators[0].GetComponent<Unity.Netcode.NetworkObject>());
            var so = new UnityEditor.SerializedObject(coordinators[0]);
            foreach (string field in new[] { "_settings", "_weapon", "_orbPrefab" })
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
        }

        [Test]
        public void ResonanceMeter_OnePerSession_Networked()
        {
            // 공용 게이지는 세션 동안 상주하는 Ship 씬에 하나 (행성을 오가도 유지)
            var meters = LevelAssert.FindInScene<Game.Combat.ResonanceMeter>(_scene);
            Assert.AreEqual(1, meters.Length);
            Assert.IsNotNull(meters[0].GetComponent<Unity.Netcode.NetworkObject>());
            Assert.IsNotNull(new UnityEditor.SerializedObject(meters[0]).FindProperty("_settings").objectReferenceValue);
        }

        [Test]
        public void PlanetTravel_OnePerSession_Networked()
        {
            // 행성이 바뀌는 동안에도 남아 있어야 하므로 상주하는 Ship 씬에 하나
            var travels = LevelAssert.FindInScene<PlanetTravel>(_scene);
            Assert.AreEqual(1, travels.Length);
            Assert.IsNotNull(travels[0].GetComponent<Unity.Netcode.NetworkObject>());
        }

        [Test]
        public void ExitDoor_IsClickableNetworkObject_AtRoomEdge()
        {
            ShipDoor door = LevelAssert.FindInScene<ShipDoor>(_scene).Single();
            Assert.IsNotNull(door.GetComponent<Unity.Netcode.NetworkObject>(), "문 요청은 RPC로 오므로 NetworkObject가 있어야 함");

            var so = new SerializedObject(door);
            var settings = (Game.Player.InteractionSettings)so.FindProperty("_settings").objectReferenceValue;
            var doorPoint = (Transform)so.FindProperty("_doorPoint").objectReferenceValue;
            Assert.IsNotNull(settings);
            Assert.IsNotNull(doorPoint);
            Assert.IsNotNull(so.FindProperty("_doorVisual").objectReferenceValue);

            // 클릭 레이가 맞을 수 있어야 한다: 트리거 콜라이더가 InteractionSettings의 레이어에 있음
            Collider click = door.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => c.isTrigger);
            Assert.IsNotNull(click, "클릭용 트리거 콜라이더 없음");
            Assert.AreNotEqual(0, settings.InteractableMask.value & (1 << click.gameObject.layer), "클릭 콜라이더가 Interactable 레이어가 아님");

            // 거리 검증 기준점이 방 가운데(FBX 피벗)가 아니라 실제 문 위치.
            // 방 가운데 = 벽 숨김이 쓰는 중심 (스폰 위치는 엔진을 피해 문 쪽으로 옮겨져 있어 기준이 못 된다)
            ShipWallFader fader = LevelAssert.FindInScene<ShipWallFader>(_scene).Single();
            Vector3 center = ((Transform)new SerializedObject(fader).FindProperty("_center").objectReferenceValue).position;
            Vector3 radial = doorPoint.position - center;
            radial.y = 0f;
            Assert.Greater(radial.magnitude, 5f, "문 기준점이 방 가장자리에 있지 않음");
        }

        [Test]
        public void SpawnPoints_NeedToWalkToDoor()
        {
            // 스폰하자마자 문 범위 안이면 실수로 바로 나갈 수 있다
            ShipDoor door = LevelAssert.FindInScene<ShipDoor>(_scene).Single();
            var so = new SerializedObject(door);
            var settings = (Game.Player.InteractionSettings)so.FindProperty("_settings").objectReferenceValue;
            var doorPoint = (Transform)so.FindProperty("_doorPoint").objectReferenceValue;
            foreach (Transform point in Points())
            {
                Vector3 d = doorPoint.position - point.position;
                d.y = 0f;
                Assert.Greater(d.magnitude, settings.InteractRange, $"{point.name}가 문 범위 안에서 시작함");
            }
        }

        private Transform[] Points() =>
            LevelAssert.FindInScene<SpawnPoint>(_scene).Select(p => p.transform).ToArray();
    }
}
