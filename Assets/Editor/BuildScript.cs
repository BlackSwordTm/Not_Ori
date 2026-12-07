using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NotOri
{
    /// <summary>Сборка Windows-билда из редактора и из CI (batchmode).</summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Forest.unity";
        const string OutputPath = "Builds/Windows/NotOri.exe";

        [MenuItem("Not Ori/Собрать Windows-билд")]
        public static void BuildWindows()
        {
            string[] scenes = { ScenePath };
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Not Ori] Билд готов: {OutputPath} ({summary.totalSize / (1024 * 1024)} МБ, {summary.totalTime})");
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError($"[Not Ori] Сборка не удалась: {summary.result}, ошибок: {summary.totalErrors}");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }
    }
}
