#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TetrisLeaderboard.Editor
{
    /// <summary>
    /// Builds the Windows standalone executable consumed by UnityLauncher.java.
    /// Menu: Tools -> Tetris 3D -> Build Windows Executable
    /// CLI:  Unity.exe -batchmode -quit -projectPath TetrisLeaderboard3D -executeMethod TetrisLeaderboard.Editor.BuildScript.BuildWindows
    /// </summary>
    public static class BuildScript
    {
        private const string OutputExe = "Builds/Windows/TetrisLeaderboard3D.exe";
        private const string ScenePath = "Assets/Scenes/MainLeaderboard.unity";

        [MenuItem("Tools/Tetris 3D/Build Windows Executable")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath))
            {
                LeaderboardSceneBuilder.BuildAll();
            }

            string outDir = Path.GetDirectoryName(OutputExe);
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new string[] { ScenePath },
                locationPathName = OutputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Tetris 3D] Build succeeded: " + Path.GetFullPath(OutputExe)
                    + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
            }
            else
            {
                Debug.LogError("[Tetris 3D] Build failed: " + report.summary.result);
            }
        }
    }
}
#endif
