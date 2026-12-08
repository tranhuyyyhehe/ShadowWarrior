using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ShadowWarrior.EditorTools
{
    public static class BuildGame
    {
        const string OutputDir = "Builds/Windows";
        const string ExeName = "ShadowWarrior.exe";

        [MenuItem("Shadow Warrior/Build Windows")]
        public static void BuildWindowsMenu()
        {
            BuildWindows();
        }

        public static void BuildWindows()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            string outPath = Path.Combine(OutputDir, ExeName);
            Directory.CreateDirectory(OutputDir);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outPath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[BuildGame] {summary.result} -> {Path.GetFullPath(outPath)} | {summary.totalSize / (1024f * 1024f):F1} MB | {summary.totalErrors} errors | {summary.totalTime}");

            if (Application.isBatchMode)
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
