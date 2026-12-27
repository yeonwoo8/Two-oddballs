using System.Collections.Generic;
using System.Linq;
using Game.Combat;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests.EditMode
{
    /// <summary>`docs/POLICY.md`의 자석펫 표를 실제 규칙 코드와 에셋에 넣어 본다.</summary>
    public sealed class PetPolicyTests
    {
        private const string Yes = "O";
        private const string None = "-";

        private static IEnumerable<TestCaseData> RangeCases() => PolicyTable.Cases("PET-R");
        private static IEnumerable<TestCaseData> PileCases() => PolicyTable.Cases("PET-P");

        // 칸: 사례, 규칙, 내 거리, 동료 거리(- = 펫 없음), 줍는 사람
        [TestCaseSource(nameof(RangeCases))]
        public void WhoTakes(string[] row)
        {
            float radius = Settings().Radius;
            float mine = Square(row[2]), other = row[3] == None ? float.MaxValue : Square(row[3]);
            bool iCan = MagnetRules.InRange(mine, radius), otherCan = MagnetRules.InRange(other, radius);
            bool me = iCan && (!otherCan || MagnetRules.IsMine(mine, 0, other, 1));
            bool friend = otherCan && (!iCan || MagnetRules.IsMine(other, 1, mine, 0));
            Assert.IsFalse(me && friend, "한 명만");
            Assert.AreEqual(row[4], me ? "나" : friend ? "동료" : None);
        }

        // 칸: 사례, 규칙, 펫이 줍는 아이템, 내가 버림, 떨어진 지(초), 줍나
        [TestCaseSource(nameof(PileCases))]
        public void WhatIsTaken(string[] row) => Assert.AreEqual(row[5] == Yes,
            MagnetRules.CanCollect(row[2] == Yes, row[3] == Yes, double.Parse(row[4]), Settings().SettleSeconds));

        [Test, Policy("PET-05")]
        public void SameDistance_ExactlyOneTakes() => Assert.AreNotEqual(MagnetRules.IsMine(4f, 0, 4f, 1), MagnetRules.IsMine(4f, 1, 4f, 0));

        // 칸: 펫, 범위, 간격, 첫 대기
        [Test, Policy("PET-04")]
        public void Numbers_MatchAsset()
        {
            string[] row = PolicyTable.Rows(c => c == "Magnet Pet").Single(r => r.Length == 4);
            Assert.AreEqual(row[1], Settings().Radius.ToString("0.0"));
            Assert.AreEqual(row[2], Settings().Interval.ToString("0.00"));
            Assert.AreEqual(row[3], Settings().SettleSeconds.ToString("0.0"));
        }

        [Test, Policy("PET-02")]
        public void CollectsGoldAndGems_NotUsableItems()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Data/Items/ItemCatalog.asset");
            for (int i = 0; i < catalog.Count; i++)
                Assert.AreEqual(catalog.Get(i).HealAmount == 0, catalog.Get(i).PetCollects, catalog.Get(i).name);
        }

        private static float Square(string meters) => float.Parse(meters) * float.Parse(meters);

        private static MagnetPetSettings Settings() => AssetDatabase.LoadAssetAtPath<MagnetPetSettings>("Assets/_Project/Data/Items/MagnetPetSettings.asset");
    }
}
