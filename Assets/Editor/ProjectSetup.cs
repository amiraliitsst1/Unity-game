using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IranHighway.Core;

namespace IranHighway.EditorTools
{
    /// <summary>
    /// Prepares the project on first open: creates the bootstrap scene, registers it in build
    /// settings and applies Android player settings. Safe to run many times.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string PackageName = "com.iranhighway.game";
        public const string ProductName = "Iran Highway";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (SessionState.GetBool("IranHighway.SetupDone", false)) return;
                SessionState.SetBool("IranHighway.SetupDone", true);
                EnsureProject(false);
            };
        }

        [MenuItem("Iran Highway/Setup Project")]
        public static void SetupFromMenu()
        {
            EnsureProject(true);
        }

        public static void EnsureProject(bool forceSceneRebuild)
        {
            EnsureScene(forceSceneRebuild);
            EnsureBuildSettings();
            ApplyPlayerSettings();
        }

        /// <summary>Creates Assets/Scenes/Main.unity with one GameBootstrap object if it does not exist.</summary>
        public static void EnsureScene(bool rebuild)
        {
            if (rebuild || !File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("GameBootstrap");
                go.AddComponent<GameBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
        }

        public static void EnsureBuildSettings()
        {
            var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = scenes;
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Iran Highway Team";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.forceInternetPermission = false;

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.SplashScreen.show = false;

            QualitySettings.vSyncCount = 0;
            AssetDatabase.SaveAssets();
        }
    }
}
