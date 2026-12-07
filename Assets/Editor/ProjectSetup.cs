using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Одноразовая настройка проекта: создаёт игровую сцену с GameBootstrap, прописывает её
/// в Build Settings и выставляет параметры билда. Запускается автоматически при открытии
/// проекта, пока сцена не создана. Есть ручной пункт меню для пересборки.
/// </summary>
[InitializeOnLoad]
static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Forest.unity";

    static ProjectSetup()
    {
        EditorApplication.delayCall += EnsureSetup;
    }

    [MenuItem("Not Ori/Пересобрать игровую сцену")]
    static void Rebuild()
    {
        BuildScene();
    }

    static void EnsureSetup()
    {
        bool sceneExists = File.Exists(ScenePath);
        bool inBuild = false;

        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.path == ScenePath && scene.enabled)
                inBuild = true;
        }

        if (!sceneExists || !inBuild)
        {
            BuildScene();
            return;
        }

        ApplyPlayerSettings();
    }

    static void BuildScene()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject game = new GameObject("Game");
        GameBootstrap bootstrap = game.AddComponent<GameBootstrap>();
        bootstrap.movementConfig = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(
            "Assets/Configs/PlayerMovementConfig.asset");

        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };

        ApplyPlayerSettings();
        AssetDatabase.SaveAssets();

        Debug.Log("[Not Ori] Игровая сцена создана: " + ScenePath);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    static void ApplyPlayerSettings()
    {
        PlayerSettings.companyName = "Московский Политех";
        PlayerSettings.productName = "Not Ori — Дух леса";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = true;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;
    }
}
