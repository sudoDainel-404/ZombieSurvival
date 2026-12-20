#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

// Runs automatically the first time the project opens:
// creates Assets/Scenes/Main.unity, adds it to Build Settings, applies Android settings.
// Manual run: menu  Zombie > Setup Project.
[InitializeOnLoad]
public static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static ProjectSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(ScenePath)) Setup();
        };
    }

    [MenuItem("Zombie/Setup Project")]
    public static void Setup()
    {
        Directory.CreateDirectory("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "MyCompany";
        PlayerSettings.productName = "Zombie Survival";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.mycompany.zombiesurvival");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        // shaders that are looked up by name at runtime must be included in builds
        AlwaysInclude("Standard");
        AlwaysInclude("Unlit/Color");
        AlwaysInclude("Sprites/Default");
        AlwaysInclude("Skybox/Procedural");
        AlwaysInclude("GUI/Text Shader");
        KeepNormalMapVariant();

        AssetDatabase.SaveAssets();
        Debug.Log("Zombie Survival: setup finished. Open Assets/Scenes/Main.unity and press Play.");
    }

    // A material that uses a normal map keeps the "normal map" shader variant in builds,
    // so bricks and cracks keep their depth on the phone too.
    static void KeepNormalMapVariant()
    {
        const string path = "Assets/Resources/NormalMapKeepAlive.mat";
        if (File.Exists(path)) return;
        Shader std = Shader.Find("Standard");
        if (std == null) return;
        Directory.CreateDirectory("Assets/Resources");
        Material m = new Material(std);
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_BumpMap", Texture2D.normalTexture);
        AssetDatabase.CreateAsset(m, path);
    }

    static void AlwaysInclude(string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) return;

        Object settings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        if (settings == null) return;

        SerializedObject so = new SerializedObject(settings);
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;

        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
        so.ApplyModifiedProperties();
    }

    [MenuItem("Zombie/Build APK")]
    public static void BuildApk()
    {
        if (!File.Exists(ScenePath)) Setup();
        Directory.CreateDirectory("Builds");

        BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/ZombieSurvival.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
    }
}
#endif
