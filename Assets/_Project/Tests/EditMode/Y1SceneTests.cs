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
    }
}
