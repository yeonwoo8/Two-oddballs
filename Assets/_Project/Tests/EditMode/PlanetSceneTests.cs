using System.Linq;
using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests.EditMode
{
    /// <summary>
    /// 모든 행성 씬이 지켜야 하는 것: 착륙 지점·경계·장애물·길찾기·땅 높이·빌드 설정. 행성마다 상속해 같은 검사를 돌린다.
    /// 씬은 additive로 열고 끝나면 닫아, 지금 열려 있는 씬을 건드리지 않는다.
    /// </summary>
    public abstract class PlanetSceneTests
    {
        protected const float GroundRadius = 30f;

        private readonly string _name;
        private Scene _scene;

        /// <param name="name">씬과 PlanetData의 이름 (Y1, Y2...).</param>
        protected PlanetSceneTests(string name) => _name = name;

        private string ScenePath => $"Assets/_Project/Scenes/{_name}.unity";
        private string PlanetPath => $"Assets/_Project/Data/Planets/{_name}.asset";

        protected Scene OpenedScene => _scene;
        protected abstract int ExpectedSpawners { get; }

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
            PlanetSurface surface = Ground().CreateSurface();
            const float startRadius = GroundRadius - 5f; // 돔이라 가운데에서 수평으로 쏘면 가장자리 경계 위로 지나간다

            for (int deg = 0; deg < 360; deg += 2)
            {
                Vector3 dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                Vector3 from = dir * startRadius;
                from.y = surface.HeightAt(new float2(from.x, from.z)) + 1f;
                Assert.IsTrue(Physics.Raycast(from, dir, out RaycastHit hit, 10f, mask),
                    $"{deg}° 방향에 경계 틈이 있음");
                Assert.Greater(startRadius + hit.distance, GroundRadius - 1.5f, $"{deg}° 방향 경계가 바닥 안쪽으로 너무 들어옴");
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

        [Test]
        public void Obstacles_AreAxisAlignedBoxes_OnObstacleLayer()
        {
            // 에너지탄은 장애물을 XZ 축 정렬 사각형으로 본다. 회전된 박스가 섞이면 탄이 허공에서 튕긴다
            int layer = LayerMask.NameToLayer(Game.Combat.ObstacleFieldBuilder.ObstacleLayer);
            Assert.AreNotEqual(-1, layer, "Obstacle 레이어 없음");

            BoxCollider[] boxes = LevelAssert.FindInScene<BoxCollider>(_scene).Where(b => b.gameObject.layer == layer).ToArray();
            Assert.Greater(boxes.Length, 0, "Obstacle 레이어 장애물이 없음");
            foreach (BoxCollider box in boxes)
            {
                Vector3 e = box.transform.eulerAngles;
                Assert.AreEqual(0f, Mathf.DeltaAngle(e.x, 0f), 0.01f, $"{box.name} X 회전");
                Assert.AreEqual(0f, Mathf.DeltaAngle(e.z, 0f), 0.01f, $"{box.name} Z 회전");
                Assert.AreEqual(0f, Mathf.Repeat(e.y + 0.01f, 90f), 0.05f, $"{box.name} Y 회전이 90°의 배수가 아님");
            }
        }

        [Test]
        public void ObstacleField_HasOneBoxPerObstacle()
        {
            int layer = LayerMask.NameToLayer(Game.Combat.ObstacleFieldBuilder.ObstacleLayer);
            int expected = LevelAssert.FindInScene<BoxCollider>(_scene).Count(b => b.gameObject.layer == layer && !b.isTrigger);
            Assert.AreEqual(expected, Game.Combat.ObstacleFieldBuilder.Build(_scene).Count);
        }

        [Test]
        public void Ship_BlocksBolts()
        {
            // 우주선 몸체(보이는 메시)를 에너지탄 장애물 사각형이 덮어야 탄이 통과하지 않는다
            GameObject ship = _scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .First(t => t.name == "ShipBody_Placeholder").gameObject;
            Bounds body = ship.GetComponent<Renderer>().bounds;

            var field = Game.Combat.ObstacleFieldBuilder.Build(_scene);
            var center = new Unity.Mathematics.float2(body.center.x, body.center.z);
            var outside = center + new Unity.Mathematics.float2(0f, body.extents.z + 5f);
            Assert.IsTrue(field.Sweep(outside, center, 0f, out float t, out _), "우주선 쪽으로 쏜 탄이 아무것도 맞지 않음");
            Assert.Less(t, 1f);
        }

        [Test]
        public void EnemySpawner_IsNetworked_AndPrefabSet()
        {
            Game.Combat.EnemySpawner[] spawners = LevelAssert.FindInScene<Game.Combat.EnemySpawner>(_scene);
            Assert.AreEqual(ExpectedSpawners, spawners.Length);
            foreach (Game.Combat.EnemySpawner spawner in spawners)
            {
                Assert.IsNotNull(spawner.GetComponent<Unity.Netcode.NetworkObject>(), "씬 NetworkObject여야 서버에서 OnNetworkSpawn이 불린다");
                Assert.IsNotNull(new SerializedObject(spawner).FindProperty("_enemyPrefab").objectReferenceValue);
                Assert.Greater(spawner.SpawnPoints.Count, 0);
            }
        }

        [Test]
        public void EnemySpawnPoints_OnNavMesh_AndReachLandingPoints()
        {
            // 몬스터가 스폰 지점에서 착륙 지점(플레이어가 내리는 곳)까지 걸어갈 수 있어야 한다
            var spawnPoints = LevelAssert.FindInScene<Game.Combat.EnemySpawner>(_scene).SelectMany(s => s.SpawnPoints);
            var path = new UnityEngine.AI.NavMeshPath();
            foreach (Transform spawn in spawnPoints)
            {
                Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(spawn.position, out UnityEngine.AI.NavMeshHit hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas),
                    $"{spawn.name}이 NavMesh 밖 (NavMesh를 다시 구웠는지 확인)");
                foreach (Transform landing in Points())
                {
                    UnityEngine.AI.NavMesh.SamplePosition(landing.position, out UnityEngine.AI.NavMeshHit end, 1f, UnityEngine.AI.NavMesh.AllAreas);
                    UnityEngine.AI.NavMesh.CalculatePath(hit.position, end.position, UnityEngine.AI.NavMesh.AllAreas, path);
                    Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, path.status, $"{spawn.name} → {landing.name} 길 없음");
                }
            }
        }

        [Test]
        public void GroundMesh_MatchesPlanetSurface()
        {
            // 걷는 바닥(메시)과 탄·몬스터 높이(공식)가 다르면 몬스터가 묻히거나 뜬다 → 값을 바꾸면 Tools > Planet > Rebuild Ground
            PlanetSurface surface = Ground().CreateSurface();
            Assert.AreEqual(GroundRadius, surface.WalkRadius);
            var collider = Ground().GetComponent<MeshCollider>();
            Assert.AreSame(collider.sharedMesh, Ground().GetComponent<MeshFilter>().sharedMesh);
            for (int deg = 0; deg < 360; deg += 15)
            for (float r = 0f; r < GroundRadius - 0.5f; r += 1.7f)
            {
                Vector3 p = Quaternion.Euler(0f, deg, 0f) * Vector3.forward * r;
                float height = surface.HeightAt(new float2(p.x, p.z));
                Assert.IsTrue(collider.Raycast(new Ray(new Vector3(p.x, 10f, p.z), Vector3.down), out RaycastHit hit, 50f), $"{p} 아래 바닥 없음");
                Assert.AreEqual(height, hit.point.y, 0.03f, $"{p}의 메시 높이가 공식과 다름");
            }
        }

        [Test]
        public void GroundSlope_IsWalkable()
        {
            var controller = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab").GetComponent<CharacterController>();
            Assert.Less(Ground().CreateSurface().EdgeSlopeDegrees, controller.slopeLimit - 5f);
        }

        [Test]
        public void Obstacles_ReachIntoGround()
        {
            // 내리막 쪽 모서리가 떠 있으면 틈으로 보이고, 몬스터 길(NavMesh)도 그 밑으로 난다
            PlanetSurface surface = Ground().CreateSurface();
            int layer = LayerMask.NameToLayer(Game.Combat.ObstacleFieldBuilder.ObstacleLayer);
            foreach (BoxCollider box in LevelAssert.FindInScene<BoxCollider>(_scene).Where(b => b.gameObject.layer == layer && b.name.StartsWith("Obstacle_")))
            {
                Bounds b = box.bounds;
                foreach (float x in new[] { b.min.x, b.max.x })
                foreach (float z in new[] { b.min.z, b.max.z })
                    Assert.LessOrEqual(b.min.y, surface.HeightAt(new float2(x, z)) + 0.01f, $"{box.name} 모서리가 땅에서 뜸");
            }
        }

        [Test]
        public void EveryPillar_IsBreakable_AndListedOnce()
        {
            WallDamage damage = LevelAssert.FindInScene<WallDamage>(_scene).Single();
            Assert.IsNotNull(damage.GetComponent<Unity.Netcode.NetworkObject>(), "씬 NetworkObject여야 벽 상태가 동기화된다");

            BreakableWall[] walls = Enumerable.Range(0, damage.Count).Select(damage.Wall).ToArray();
            BoxCollider[] pillars = LevelAssert.FindInScene<BoxCollider>(_scene).Where(b => b.name.StartsWith("Obstacle_")).ToArray();
            CollectionAssert.AreEquivalent(pillars.Select(b => b.name), walls.Select(w => w.name), "새 기둥을 놓았으면 WallDamage 목록에도 넣어야 함");

            var kit = (WallKit)new SerializedObject(damage).FindProperty("_kit").objectReferenceValue;
            PlanetSurface surface = Ground().CreateSurface();
            foreach (BoxCollider pillar in pillars)
            {
                Bounds b = pillar.bounds;
                Assert.DoesNotThrow(() => new WallLayout(new float2(b.center.x, b.center.z), b.min.y, b.size, kit.Shell, kit.PieceSize, surface), pillar.name);
                Assert.IsFalse(GameObjectUtility.GetStaticEditorFlags(pillar.gameObject).HasFlag(StaticEditorFlags.BatchingStatic),
                    $"{pillar.name}: 정적 배칭이면 빌드에서 메시를 바꿔도 안 보인다");
            }
        }

        [Test]
        public void WallKit_MeshesAreReadable()
        {
            var kit = (WallKit)new SerializedObject(LevelAssert.FindInScene<WallDamage>(_scene).Single()).FindProperty("_kit").objectReferenceValue;
            foreach (Mesh mesh in kit.Pieces.Concat(kit.Corners).Concat(kit.Chunks).Append(kit.Core).Append(kit.Cap))
            {
                Assert.IsNotNull(mesh);
                Assert.IsTrue(mesh.isReadable, $"{mesh.name}: Read/Write가 꺼져 있으면 빌드에서 벽이 안 만들어진다");
            }
        }

        private PlanetGround Ground() => LevelAssert.FindInScene<PlanetGround>(_scene).Single();

        private Transform[] Points() =>
            LevelAssert.FindInScene<LandingPoint>(_scene).Select(p => p.transform).ToArray();
    }
}
