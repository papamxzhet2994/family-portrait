using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FamilyPortrait.Editor
{
    internal static class WindowsPerformanceBuild
    {
        [MenuItem("Family Portrait/CHILDHOOD I/Сборка для профилирования (Windows)")]
        private static void BuildFromMenu()
        {
            string path = EditorUtility.SaveFilePanel("Сборка для профилирования", "", "FamilyPortrait-Perf", "exe");
            if (!string.IsNullOrEmpty(path))
                BuildAt(path);
        }

        // Unity -batchmode -quit -projectPath ... -executeMethod FamilyPortrait.Editor.WindowsPerformanceBuild.Build
        //       -fp-build-output C:\Bench\FamilyPortrait-Perf.exe
        public static void Build()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int output = Array.IndexOf(args, "-fp-build-output");
            if (output < 0 || output == args.Length - 1)
                throw new BuildFailedException("Expected -fp-build-output followed by a Windows .exe path.");
            BuildAt(args[output + 1]);
        }

        private static void BuildAt(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("The profiling build needs an .exe output path.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Install Unity Windows Build Support for the selected scripting backend.");
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("Stop Play Mode before building.");

            // Keep benchmark checkpoints and profile data apart from the retail player.
            string originalName = PlayerSettings.productName;
            bool frameTiming = PlayerSettings.enableFrameTimingStats;
            bool background = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.productName = originalName + " Perf";
                PlayerSettings.enableFrameTimingStats = true;
                PlayerSettings.runInBackground = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                    locationPathName = Path.GetFullPath(path),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Windows profiling build: " + report.summary.result);
                Debug.Log("Windows profiling build: " + report.summary.outputPath);
            }
            finally
            {
                PlayerSettings.productName = originalName;
                PlayerSettings.enableFrameTimingStats = frameTiming;
                PlayerSettings.runInBackground = background;
            }
        }
    }
}
