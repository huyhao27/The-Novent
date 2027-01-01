using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Novent.Editor
{
    /// <summary>Windows builds outside the repository: one to run two games on a machine, and the one players get.</summary>
    public sealed class DevBuild : IPostprocessBuildWithReport
    {
        public const string Output = "F:/novent-build/dev/Novent.exe";
        public const string ReleaseOutput = "F:/novent-build/release/TheNovent.exe";
        // The release code with DevDrive in it, so that a script can play it. Never for players.
        public const string DrivenOutput = "F:/novent-build/release-drive/TheNovent.exe";
        private const string NoticesFile = "THIRD-PARTY-NOTICES.txt";

        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            var summary = report.summary;
            if (summary.platform != BuildTarget.StandaloneWindows64 || (summary.options & BuildOptions.Development) != 0)
            {
                return;
            }

            var source = Path.Combine(Application.dataPath, "..", NoticesFile);
            var destination = Path.Combine(Path.GetDirectoryName(summary.outputPath), NoticesFile);
            File.Copy(source, destination, overwrite: true);
        }

        [MenuItem("Novent/Build/Dev Windows")]
        public static void Windows()
        {
            Build(Output, BuildOptions.Development);
        }

        [MenuItem("Novent/Build/Release Windows")]
        public static void Release()
        {
            Build(ReleaseOutput, BuildOptions.None);
        }

        [MenuItem("Novent/Build/Release Windows, driven by a script")]
        public static void ReleaseDriven()
        {
            Build(DrivenOutput, BuildOptions.None, "NOVENT_DRIVE");
        }

        private static void Build(string output, BuildOptions options, params string[] defines)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = DevScenesBuildFilter.FilterForRelease(
                    EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    (options & BuildOptions.Development) != 0),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = options,
                extraScriptingDefines = defines
            });
            var summary = report.summary;
            var line = $"[Build] {summary.result}: {output}, {summary.totalSize / 1048576} MB, {summary.totalErrors} error(s), {summary.totalTime.TotalSeconds:0} s";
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
