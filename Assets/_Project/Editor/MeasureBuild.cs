using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>측정용 Windows 빌드 (Builds/Measure). 이 빌드에만 ODDBALLS_MEASURE를 넣어 일반 빌드에는 측정 코드가 없다.</summary>
    public static class MeasureBuild
    {
        public const string OutputPath = "Builds/Measure/TwoOddballs.exe";

        [MenuItem("Tools/Measure/Build Measure Player")]
        public static void Build()
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = new[] { "ODDBALLS_MEASURE" },
            });
            Debug.Log($"[MeasureBuild] {report.summary.result}, errors {report.summary.totalErrors}, {report.summary.totalSize / 1048576} MB -> {OutputPath}");
        }
    }
}
