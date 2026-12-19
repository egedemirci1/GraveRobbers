#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using GraveRobbers.MainMenu;

public static class MainMenuSceneBuilder
{
    const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

    [MenuItem("GraveRobbers/Build Main Menu Scene")]
    public static void Build()
    {
        var clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/_Project/MainMenu/Media/MenuBackground.mp4");
        var shader = Shader.Find("GraveRobbers/MenuBackdrop");
        if (clip == null || shader == null)
        {
            Debug.LogError("Menu video or shader could not be loaded.");
            return;
        }
        if (File.Exists(ScenePath))
        {
            Debug.LogWarning("MainMenu scene already exists. Builder left it unchanged.");
            return;
        }
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var camera = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener));
        camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        camera.GetComponent<Camera>().backgroundColor = Color.black;
        var light = new GameObject("Menu Light", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0;
        var root = new GameObject("Main Menu");
        var backdrop = root.AddComponent<MenuBackdrop>();
        var serialized = new SerializedObject(backdrop);
        serialized.FindProperty("clip").objectReferenceValue = clip;
        serialized.FindProperty("fallback").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/MainMenu/Media/MenuStill.png");
        serialized.FindProperty("effectShader").objectReferenceValue = shader;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        var screen = root.AddComponent<MainMenuScreen>();
        serialized = new SerializedObject(screen);
        serialized.FindProperty("backdrop").objectReferenceValue = backdrop;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(scene, ScenePath);
        SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
        var scenes = EditorBuildSettings.scenes.ToList();
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Main menu scene created and added to Build Settings.");
    }
}
#endif

