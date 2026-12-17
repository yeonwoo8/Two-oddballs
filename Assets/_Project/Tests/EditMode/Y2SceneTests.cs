using System.Linq;
using Game.Combat;
using Game.Level;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>레벨 검증: Y2 고리 행성 (공통 검사 + 평평한 땅, 이 행성 보석을 떨어뜨리는 몬스터).</summary>
    public class Y2SceneTests : PlanetSceneTests
    {
        public Y2SceneTests() : base("Y2") { }

        protected override int ExpectedSpawners => 1; // 잡몹만 (대형 몬스터는 플레이테스트 후)

        [Test]
        public void Ground_IsFlatInTheMiddle()
        {
            // 기둥 위에서 먼 고리를 쏘는 행성이라 가운데는 평지, 바깥은 언덕 (기획서 11장)
            PlanetSurface surface = LevelAssert.FindInScene<PlanetGround>(OpenedScene).Single().CreateSurface();
            for (int deg = 0; deg < 360; deg += 15)
                for (float r = 0f; r <= 15f; r += 2.5f) // 평지 22m에서 저폴리 격자 두 칸 안쪽
                {
                    Vector3 p = Quaternion.Euler(0f, deg, 0f) * Vector3.forward * r;
                    Assert.AreEqual(0f, surface.HeightAt(new Unity.Mathematics.float2(p.x, p.z)), 1e-4f, $"{p}");
                }
            Assert.IsFalse(surface.IsFlat, "바깥 언덕");
        }

        [Test]
        public void Enemies_DropThisPlanetsGem()
        {
            // 다른 행성 보석이 나오면 엔진을 영영 못 채운다
            ItemData gem = AssetDatabase.LoadAssetAtPath<PlanetData>("Assets/_Project/Data/Planets/Y2.asset").GemItem;
            foreach (EnemySpawner spawner in LevelAssert.FindInScene<EnemySpawner>(OpenedScene))
            {
                var enemy = (Enemy)new SerializedObject(spawner).FindProperty("_enemyPrefab").objectReferenceValue;
                var table = new SerializedObject(new SerializedObject(enemy.GetComponent<EnemyDropper>()).FindProperty("_table").objectReferenceValue);
                SerializedProperty rows = table.FindProperty("_rows");
                Object[] items = Enumerable.Range(0, rows.arraySize)
                    .Select(i => rows.GetArrayElementAtIndex(i).FindPropertyRelative("Item").objectReferenceValue).ToArray();
                CollectionAssert.Contains(items, gem, enemy.name);
            }
        }
    }
}
