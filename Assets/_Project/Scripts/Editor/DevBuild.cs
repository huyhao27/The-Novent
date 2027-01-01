using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Novent.Editor
{
    /// <summary>A development build for Windows outside the repository, to run two games on one machine.</summary>
    public static class DevBuild
    {
        public const string Output = "F:/novent-build/dev/Novent.exe";

        [MenuItem("Novent/Build/Dev Windows")]
        public static void Windows()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            var summary = report.summary;
            var line = $"[Build] {summary.result}: {Output}, {summary.totalErrors} error(s), {summary.totalTime.TotalSeconds:0} s";
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(line);
            }
            else
            {
                Debug.LogError(line);
            }
        }
    }
}
