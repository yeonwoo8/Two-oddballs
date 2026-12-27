using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>`docs/POLICY.md`의 회복 표를 실제 규칙 코드와 에셋에 넣어 본다.</summary>
    public sealed class HealPolicyTests
    {
        private const int MaxHealth = 100;
        private const string Yes = "O";

        private static IEnumerable<TestCaseData> HealCases() => PolicyTable.Cases("HEAL-H");
        private static IEnumerable<TestCaseData> RegrowCases() => PolicyTable.Cases("HEAL-G");

        // 칸: 사례, 규칙, 체력, 회복량, 쓰였나, 쓴 뒤 체력
        [TestCaseSource(nameof(HealCases))]
        public void Heal(string[] row)
        {
            var health = new Health(MaxHealth);
            health.ApplyDamage(MaxHealth - int.Parse(row[2]));
            int healed = health.Heal(int.Parse(row[3]));
            Assert.AreEqual(row[4] == Yes, healed > 0, "쓰였나");
            Assert.AreEqual(int.Parse(row[5]), health.Current);
        }

        // 칸: 사례, 규칙, 지난 시간, 쓸 수 있나
        [TestCaseSource(nameof(RegrowCases))]
        public void Regrow(string[] row)
        {
            const double usedAt = 1000d;
            double regrowAt = HerbRules.RegrowAt(usedAt, Herb().RegrowSeconds);
            Assert.AreEqual(row[3] == Yes, HerbRules.IsGrown(regrowAt, usedAt + double.Parse(row[2])));
        }

        [Test, Policy("HEAL-10")]
        public void NewHerb_IsGrown() => Assert.IsTrue(HerbRules.IsGrown(default, 0d));

        // 칸: 회복, 회복량, 쓰는 키, 쓰는 곳, 행성당 개수, 다시 자라기 (개수는 PlanetSceneTests가 본다)
        [Test]
        public void Numbers_MatchAssets()
        {
            var capsule = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/_Project/Data/Items/Item_HealCapsule.asset");
            Assert.AreEqual(Row("Healing Capsule")[1], capsule.HealAmount.ToString());

            string[] herb = Row("Healing Herb");
            Assert.AreEqual(herb[1], Herb().HealAmount.ToString());
            Assert.AreEqual(herb[3], $"{Herb().Range:0.0}m 안");
            Assert.AreEqual(herb[5], Herb().RegrowSeconds.ToString("0"));
            Assert.AreEqual(0.5f, Herb().ServerTolerance, "HEAL-11");
        }

        private static string[] Row(string name) => PolicyTable.Rows(c => c == name).Single(r => r.Length == 6);

        private static HerbSettings Herb() => AssetDatabase.LoadAssetAtPath<HerbSettings>("Assets/_Project/Data/Items/HerbSettings.asset");
    }
}
