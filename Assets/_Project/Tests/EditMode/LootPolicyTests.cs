using System.Collections.Generic;
using Game.Combat;
using Game.Player;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>`docs/POLICY.md`의 떨어뜨리기·줍기 표를 실제 규칙 코드와 에셋에 넣어 본다.</summary>
    public sealed class LootPolicyTests
    {
        private const string Yes = "O";

        private static IEnumerable<TestCaseData> PickCases() => PolicyTable.Cases("LOOT-T");
        private static IEnumerable<TestCaseData> CleanupCases() => PolicyTable.Cases("LOOT-C");

        // 칸: 사례, 규칙, 내 위치, 뭉치 위치, 죽음, 줍나
        [TestCaseSource(nameof(PickCases))]
        public void WhoCanPick(string[] row) =>
            Assert.AreEqual(row[5] == Yes, DropRules.CanPick(Place(row[2]), Place(row[3]), row[4] == Yes));

        // 칸: 사례, 규칙, 뭉치 위치, 떨어진 지(초), 행성에 사람, 사라지나
        [TestCaseSource(nameof(CleanupCases))]
        public void WhenRemoved(string[] row)
        {
            var settings = AssetDatabase.LoadAssetAtPath<LootSettings>("Assets/_Project/Data/Items/LootSettings.asset");
            Assert.AreEqual(row[5] == Yes, DropRules.ShouldRemove(Place(row[2]), double.Parse(row[3]), settings.Lifetime, row[4] == Yes));
        }

        private static PlayerPlace Place(string name)
        {
            Assert.That(name, Is.EqualTo("행성").Or.EqualTo("우주선"));
            return name == "행성" ? PlayerPlace.OnPlanet : PlayerPlace.InShip;
        }
    }
}
