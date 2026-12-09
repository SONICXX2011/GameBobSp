using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

/// <summary>
/// Editor helpers (Unity menu: SpongeBob ▸ ...):
///  1) Setup Scene — creates Assets/Scenes/Main.unity with a Main Camera, a Directional Light
///     and one "WorldBuilder" GameObject (the script builds the whole game at runtime).
///  2) Build Android APK — switches to Android, sets the package name and builds
///     Builds/SpongeBob3D.apk. Requires the Android Build Support module in Unity Hub.
/// </summary>
public static class BuildAPK
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string ApkPath = "Builds/SpongeBob3D.apk";
    const string PackageName = "com.sb3dfangame.spongebobpatrick";

    [MenuItem("SpongeBob/1) Setup Scene")]
    public static void SetupScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.AddComponent<CameraFollow>();
        camGo.transform.position = new Vector3(0f, 5f, 24f);
        camGo.transform.rotation = Quaternion.Euler(18f, 180f, 0f);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.6f;
        lightGo.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        var wb = new GameObject("WorldBuilder");
        wb.AddComponent<WorldBuilder>();

        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[SpongeBob3D] Scene created: " + ScenePath + " — press Play to test, or use menu SpongeBob > 2) Build Android APK");
    }

    [MenuItem("SpongeBob/2) Build Android APK")]
    public static void BuildAndroidApk()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            SetupScene();
            scene = EditorSceneManager.GetActiveScene();
        }

        PlayerSettings.companyName = "SB3DFanGame";
        PlayerSettings.productName = "SpongeBob3D";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);

        var targetGroup = BuildTargetGroup.Android;
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(targetGroup, BuildTarget.Android);
            if (!switched)
            {
                Debug.LogError("[SpongeBob3D] Could not switch to Android. Install 'Android Build Support' in Unity Hub (Installs > Add Modules).");
                return;
            }
        }

        Directory.CreateDirectory("Builds");
        string fullPath = Path.GetFullPath(ApkPath);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { scene.path },
            locationPathName = fullPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.Log("[SpongeBob3D] APK built successfully: " + fullPath);
            EditorUtility.RevealInFinder(fullPath);
        }
        else
        {
            Debug.LogError("[SpongeBob3D] APK build FAILED. Check the Console for errors. APK path would be: " + fullPath);
        }
    }
}
