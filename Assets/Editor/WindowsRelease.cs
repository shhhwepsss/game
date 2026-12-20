using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PowerFantasy.Editor
{
    /// <summary>Local Windows release entry point invoked by scripts/release-windows.ps1.</summary>
    public static class WindowsRelease
    {
        public static void Build()
        {
            string expectedVersion = Environment.GetEnvironmentVariable("STORM_RING_UNITY_VERSION");
            if (Application.unityVersion != expectedVersion)
                throw new BuildFailedException($"Use Unity {expectedVersion}, not {Application.unityVersion}.");

            string output = Environment.GetEnvironmentVariable("STORM_RING_BUILD_OUTPUT");
            if (string.IsNullOrWhiteSpace(output) || !Path.IsPathRooted(output))
                throw new BuildFailedException("STORM_RING_BUILD_OUTPUT must be an absolute path.");
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("Enable at least one scene before building.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new BuildFailedException("Install Windows Build Support for this Unity version.");
            if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
                throw new BuildFailedException("The output folder must be empty.");
            Directory.CreateDirectory(output);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(output, "StormRing.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build failed: {report.summary.result} ({report.summary.totalErrors} errors).");
        }
    }
}
