using System.Linq;
using Game.Level;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>레벨 검증: Y1 결정평원 (공통 검사 + 광맥 주변이 돌진하기에 트여 있는지).</summary>
    public class Y1SceneTests : PlanetSceneTests
    {
        public Y1SceneTests() : base("Y1") { }

        protected override int ExpectedSpawners => 2; // 잡몹 + 엘리트

        [Test]
        public void Veins_HaveOpenChargePaths()
        {
            // 광맥을 등지고 돌진을 유도할 수 있어야 한다: 사방 24방향 중 절반은 9m 이상 트여 있을 것
            var charge = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Combat/Enemy_ShellBrute.prefab").GetComponent<Game.Combat.EnemyCharge>();
            Game.Combat.ChargeParams p = charge.Data.ToParams();
            Game.Combat.ObstacleField field = Game.Combat.ObstacleFieldBuilder.Build(OpenedScene);
            foreach (Game.Combat.Vein vein in LevelAssert.FindInScene<Game.Combat.Vein>(OpenedScene))
            {
                Vector3 v = vein.transform.position;
                int open = 0;
                for (int i = 0; i < 24; i++)
                {
                    math.sincos(math.radians(i * 15f), out float sin, out float cos);
                    if (Game.Combat.ChargeRules.PlanPath(new float2(v.x, v.z), new float2(cos, sin), 0.9f, field, GroundRadius, p).Length >= 9f) open++;
                }
                Assert.GreaterOrEqual(open, 12, $"{vein.name} 주변이 막혀 있음");
            }
        }

        [Test]
        public void Craters_AreWired_AndKeepVeinsFlat()
        {
            CraterSync sync = LevelAssert.FindInScene<CraterSync>(OpenedScene).Single();
            Assert.IsNotNull(sync.GetComponent<Unity.Netcode.NetworkObject>(), "씬 NetworkObject여야 구덩이가 동기화된다");
            var so = new SerializedObject(sync);
            Assert.IsNotNull(so.FindProperty("_settings").objectReferenceValue);
            GroundChunks chunks = LevelAssert.FindInScene<GroundChunks>(OpenedScene).Single();
            Assert.AreSame(chunks.GetComponent<PlanetGround>(), so.FindProperty("_ground").objectReferenceValue);
            Assert.IsNotNull(new SerializedObject(chunks).FindProperty("_soil").objectReferenceValue, "파인 흙 재질");

            SerializedProperty keep = so.FindProperty("_keepFlat");
            var kept = Enumerable.Range(0, keep.arraySize).Select(i => (Transform)keep.GetArrayElementAtIndex(i).FindPropertyRelative("Center").objectReferenceValue).ToArray();
            foreach (Game.Combat.Vein vein in LevelAssert.FindInScene<Game.Combat.Vein>(OpenedScene))
                CollectionAssert.Contains(kept, vein.transform, $"{vein.name}: 새 광맥을 놓았으면 CraterSync의 Keep Flat에도 넣어야 함");
        }

        [Test]
        public void Props_AreNotStaticBatched()
        {
            // 땅이 파이면 소품을 내려야 하는데, 정적 배칭이면 빌드에서만 안 움직인다
            Transform props = OpenedScene.GetRootGameObjects().Single(g => g.name == "Props").transform;
            foreach (Renderer r in props.GetComponentsInChildren<Renderer>(true))
                Assert.IsFalse(GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.BatchingStatic), r.name);
        }
    }
}
