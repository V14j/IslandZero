using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IslandZero.Editor
{
    public class BuildScript
    {
        public static void BuildWindows()
        {
            // Ensure our scene is first in build settings
            string gameScenePath = "Assets/IslandZero/Scenes/IslandZero_Game.unity";

            var scenePaths = new[] { gameScenePath };

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(gameScenePath, true)
            };
            AssetDatabase.SaveAssets();

            // Build
            string buildPath = "Builds/IslandZero/IslandZero.exe";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(buildPath));

            var options = new BuildPlayerOptions
            {
                scenes = scenePaths,
                locationPathName = buildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildScript] Build succeeded: {buildPath}");
                Debug.Log($"[BuildScript] Build size: {report.summary.totalSize} bytes");
            }
            else
            {
                Debug.LogError($"[BuildScript] Build failed: {report.summary.result}");
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error)
                            Debug.LogError($"[BuildScript] {message.content}");
                    }
                }
            }
        }
    }
}