using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Windows players to test with, each with a steam_appid.txt (480, Valve's test app) beside the exe so Steam works
    /// without a store page. Copy the folder to another PC to play over Steam.
    /// <list type="bullet">
    /// <item>The open world (the test build): the continent with its guild town and gates, in Builds/OpenWorld/.
    /// <c>Unity -batchmode -quit -projectPath . -executeMethod HunterSystem.Editor.CoopPlayerBuild.BuildOpenWorld</c></item>
    /// <item>The co-op spike: the greybox hub and gates, in Builds/Coop/.
    /// <c>Unity -batchmode -quit -projectPath . -executeMethod HunterSystem.Editor.CoopPlayerBuild.Build</c></item>
    /// </list>
    /// </summary>
    public static class CoopPlayerBuild
    {
        public const string OutputFolder = "Builds/Coop";
        public const string OpenWorldFolder = "Builds/OpenWorld";
        public const string ExeName = "HunterSystem.exe";

        /// <summary>One continent tile: without the baked tiles (not in git), the open world has no ground.</summary>
        private const string ContinentTile = "Assets/StreamingAssets/Overworld/Continent/tile_0_0.bytes";

        [MenuItem("Hunter System/Build Co-op Player (Windows)")]
        public static void Build() => BuildPlayer(GreyboxSceneBuilder.CoopScenePath, OutputFolder, "Co-op");

        [MenuItem("Hunter System/Build Open World Player (Windows)")]
        public static void BuildOpenWorld()
        {
            if (!File.Exists(ContinentTile))
            {
                Fail("Open world build: the continent's tiles are not baked. Run Hunter System > Overworld > Rebuild Continent Scene first.");
                return;
            }
            GreyboxSceneBuilder.BuildOpenWorld(); // always from the continent as it is now
            BuildPlayer(GreyboxSceneBuilder.OpenWorldScenePath, OpenWorldFolder, "Open world");
        }

        private static void BuildPlayer(string scene, string folder, string what)
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = $"{folder}/{ExeName}",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Fail($"{what} build failed: {report.summary.result}, {report.summary.totalErrors} errors.");
                return;
            }

            File.WriteAllText(Path.Combine(folder, "steam_appid.txt"), "480");
            Debug.Log($"{what} build: {Path.GetFullPath(folder)} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }

        private static void Fail(string message)
        {
            Debug.LogError(message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
}
