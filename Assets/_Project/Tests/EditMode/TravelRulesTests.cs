using System.Linq;
using Game.Combat;
using Game.Level;
using Game.Ship;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>다음 행성 출발 규칙과 행성 데이터 연결.</summary>
    public class TravelRulesTests
    {
        private static LaunchResult Check(TravelPhase phase = TravelPhase.Idle, int planet = 0, int planets = 2,
            bool full = true, int players = 2, int onPlanet = 0) =>
            TravelRules.Check(phase, planet, planets, full, players, onPlanet);

        [Test]
        public void Full_AllAboard_HasNext_Ok()
        {
            Assert.AreEqual(LaunchResult.Ok, Check());
            Assert.AreEqual(LaunchResult.Ok, Check(players: 1), "혼자여도 출발");
        }

        [Test]
        public void NotFull_Rejected() => Assert.AreEqual(LaunchResult.GaugeNotFull, Check(full: false));

        [Test]
        public void SomeoneOnPlanet_Rejected()
        {
            // 동료를 행성에 두고 떠나면 그 행성 씬과 함께 발밑이 사라진다
            Assert.AreEqual(LaunchResult.NotAllAboard, Check(onPlanet: 1));
            Assert.AreEqual(LaunchResult.NotAllAboard, Check(players: 0));
        }

        [Test]
        public void LastPlanet_Rejected()
        {
            Assert.AreEqual(LaunchResult.NoNextPlanet, Check(planet: 1));
            Assert.IsTrue(TravelRules.HasNext(0, 2));
            Assert.IsFalse(TravelRules.HasNext(1, 2));
            Assert.IsFalse(TravelRules.HasNext(0, 0));
        }

        [TestCase(TravelPhase.Countdown)]
        [TestCase(TravelPhase.Flying)]
        public void WhileTraveling_SecondRequestRejected_AndDoorLocked(TravelPhase phase)
        {
            // 두 사람이 거의 동시에 눌러도 이동은 한 번
            Assert.AreEqual(LaunchResult.AlreadyTraveling, Check(phase));
            Assert.IsTrue(TravelRules.IsDoorLocked(phase));
            Assert.IsFalse(TravelRules.IsDoorLocked(TravelPhase.Idle));
        }

        [Test]
        public void SecondsLeft_CountsDownAndStopsAtZero()
        {
            Assert.AreEqual(3, TravelRules.SecondsLeft(103.0, 100.0));
            Assert.AreEqual(3, TravelRules.SecondsLeft(103.0, 100.5));
            Assert.AreEqual(1, TravelRules.SecondsLeft(103.0, 102.5));
            Assert.AreEqual(0, TravelRules.SecondsLeft(103.0, 103.0));
            Assert.AreEqual(0, TravelRules.SecondsLeft(103.0, 110.0));
        }

        [Test]
        public void Arrive_NeedsBothLoadingAndMinimumTime()
        {
            Assert.IsFalse(TravelRules.CanArrive(false, 10.0, 99.0, 1.5f), "로딩이 늦으면 얼마든지 기다린다");
            Assert.IsFalse(TravelRules.CanArrive(true, 10.0, 11.0, 1.5f));
            Assert.IsTrue(TravelRules.CanArrive(true, 10.0, 11.5, 1.5f));
        }

        [Test]
        public void ExitDoor_WhileTraveling_Rejected()
        {
            var door = new Unity.Mathematics.float3(0f, 1.2f, 7f);
            Assert.AreEqual(ExitRequestResult.Traveling,
                ExitRequestRules.Validate(Game.Player.PlayerPlace.InShip, door, door, 3f, doorLocked: true));
        }

        // ---------- 데이터 ----------

        private static EngineSettings Settings() =>
            AssetDatabase.LoadAssetAtPath<EngineSettings>("Assets/_Project/Data/Ship/EngineSettings.asset");

        [Test]
        public void Planets_EachHasOwnGem_InCatalog_AndSceneInBuild()
        {
            EngineSettings settings = Settings();
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Data/Items/ItemCatalog.asset");
            Assert.GreaterOrEqual(settings.PlanetCount, 2);
            PlanetData[] planets = Enumerable.Range(0, settings.PlanetCount).Select(settings.GetPlanet).ToArray();
            foreach (PlanetData planet in planets)
            {
                Assert.IsNotNull(planet);
                Assert.GreaterOrEqual(catalog.IdOf(planet.GemItem), 0, $"{planet.name}의 보석이 카탈로그에 없으면 번호로 동기화할 수 없다");
                Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith($"/{planet.SceneName}.unity")), planet.SceneName);
            }
            Assert.AreEqual(planets.Length, planets.Select(p => p.GemItem).Distinct().Count(), "행성마다 다른 보석");
            Assert.AreEqual(planets.Length, planets.Select(p => p.SceneName).Distinct().Count(), "행성마다 다른 씬");
        }
    }
}
