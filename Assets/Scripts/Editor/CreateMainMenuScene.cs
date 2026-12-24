
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CreateMainMenuScene
{
    private const string MenuScenePath =
        "Assets/Scenes/MainMenu.unity";

    [MenuItem("Tools/Выживи на 2с1/Create Main Menu Scene")]
    public static void Create()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Сначала останови Play Mode.");
            return;
        }

        string mainScenePath = AssetDatabase
            .FindAssets("MainScene t:Scene")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(path =>
                Path.GetFileNameWithoutExtension(path) == "MainScene");

        if (string.IsNullOrEmpty(mainScenePath))
        {
            Debug.LogError(
                "Не найдена сцена MainScene. " +
                "Сначала сохрани основную сцену."
            );
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single
        );

        GameObject controllerObject =
            new GameObject("MainMenuController");

        controllerObject.AddComponent<MainMenuController>();

        EditorSceneManager.MarkSceneDirty(scene);

        if (!EditorSceneManager.SaveScene(scene, MenuScenePath))
        {
            Debug.LogError("Не удалось сохранить MainMenu.");
            return;
        }

        AddScenesToBuildSettings(
            MenuScenePath,
            mainScenePath
        );

        AssetDatabase.Refresh();

        Debug.Log(
            "Главное меню создано! " +
            "MainMenu добавлена первой сценой в Build Settings."
        );

        EditorUtility.DisplayDialog(
            "Готово",
            "Сцена MainMenu создана.\n\n" +
            "Она добавлена первой в Build Settings.\n" +
            "MainScene сохранена следующей.",
            "Отлично"
        );
    }

    private static void AddScenesToBuildSettings(
        string menuPath,
        string mainPath)
    {
        var scenes = EditorBuildSettings.scenes
            .Where(scene => scene.path != menuPath &&
                            scene.path != mainPath)
            .ToList();

        scenes.Insert(
            0,
            new EditorBuildSettingsScene(menuPath, true)
        );

        scenes.Insert(
            1,
            new EditorBuildSettingsScene(mainPath, true)
        );

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}