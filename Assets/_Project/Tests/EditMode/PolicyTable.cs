using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    /// <summary>이 테스트가 확인하는 정책 번호. 사례 표로 확인하지 않는 규칙에 붙인다.</summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class PolicyAttribute : Attribute
    {
        public string Id { get; }
        public PolicyAttribute(string id) => Id = id;
    }

    /// <summary>`docs/POLICY.md`의 표를 읽는다. 표에 한 줄을 더하면 테스트도 하나 늘어난다.</summary>
    public static class PolicyTable
    {
        private static string FilePath => Path.Combine(Application.dataPath, "..", "docs", "POLICY.md");

        /// <summary>첫 칸이 맞는 줄들 (칸마다 앞뒤 공백 제거).</summary>
        public static IEnumerable<string[]> Rows(Predicate<string> firstCell)
        {
            foreach (string line in File.ReadAllLines(FilePath))
            {
                if (!line.StartsWith("|")) continue;
                string[] cells = line.Trim().Trim('|').Split('|');
                for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
                if (firstCell(cells[0])) yield return cells;
            }
        }

        /// <summary>번호가 prefix로 시작하는 사례를 테스트로 만든다. 이름 예: "SHOP-C05 (SHOP-14)".</summary>
        public static IEnumerable<TestCaseData> Cases(string prefix)
        {
            foreach (string[] row in Rows(c => c.StartsWith(prefix)))
                yield return new TestCaseData((object)row).SetName($"{row[0]} ({row[1]})");
        }
    }
}
