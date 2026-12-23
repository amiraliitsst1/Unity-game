// Compile-only stubs of the UnityEditor API used by Assets/Editor.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public string path { get; set; }
        public bool IsValid() => true;
    }

    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
}

namespace UnityEditor.SceneManagement
{
    using UnityEngine.SceneManagement;

    public static class EditorSceneManager
    {
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) => new Scene();
        public static bool SaveScene(Scene scene, string path) => true;
        public static Scene OpenScene(string path) => new Scene();
    }
}

namespace UnityEditor
{
    using UnityEngine.SceneManagement;
    using UnityEditor.Build.Reporting;

    [AttributeUsage(AttributeTargets.Method)]
    public class MenuItem : Attribute
    {
        public MenuItem(string path) { }
        public MenuItem(string path, bool validate) { }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class InitializeOnLoad : Attribute { }

    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static bool isPlayingOrWillChangePlaymode => false;
        public static void Exit(int code) { }
    }

    public static class SessionState
    {
        public static bool GetBool(string key, bool def) => def;
        public static void SetBool(string key, bool value) { }
    }

    public static class AssetDatabase
    {
        public static void Refresh() { }
        public static void SaveAssets() { }
    }

    public class EditorBuildSettingsScene
    {
        public EditorBuildSettingsScene(string path, bool enabled) { }
    }

    public static class EditorBuildSettings
    {
        public static EditorBuildSettingsScene[] scenes { get; set; }
    }

    public enum BuildTarget { Android, StandaloneWindows64, iOS }
    public enum BuildTargetGroup { Android, Standalone, iOS, Unknown }
    public enum UIOrientation { Portrait, PortraitUpsideDown, LandscapeRight, LandscapeLeft, AutoRotation }
    public enum AndroidSdkVersions { AndroidApiLevelAuto = 0, AndroidApiLevel22 = 22, AndroidApiLevel24 = 24 }
    [Flags] public enum AndroidArchitecture { None = 0, ARMv7 = 1, ARM64 = 2, X86 = 4, X86_64 = 8, All = 0x7fffffff }
    public enum ScriptingImplementation { Mono2x, IL2CPP }
    public enum ColorSpace { Gamma, Linear }
    public enum BuildOptions { None = 0, Development = 1, AutoRunPlayer = 4 }
    public enum BuildResult { Unknown, Succeeded, Failed, Cancelled }

    public static class PlayerSettings
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static UIOrientation defaultInterfaceOrientation { get; set; }
        public static bool allowedAutorotateToLandscapeLeft { get; set; }
        public static bool allowedAutorotateToLandscapeRight { get; set; }
        public static bool allowedAutorotateToPortrait { get; set; }
        public static bool allowedAutorotateToPortraitUpsideDown { get; set; }
        public static ColorSpace colorSpace { get; set; }
        public static bool usePlayerLog { get; set; }
        public static void SetApplicationIdentifier(BuildTargetGroup group, string id) { }
        public static void SetScriptingBackend(BuildTargetGroup group, ScriptingImplementation impl) { }
        public static void SetGraphicsAPIs(BuildTarget target, UnityEngine.Rendering.GraphicsDeviceType[] apis) { }

        public static class Android
        {
            public static AndroidSdkVersions minSdkVersion { get; set; }
            public static AndroidSdkVersions targetSdkVersion { get; set; }
            public static AndroidArchitecture targetArchitectures { get; set; }
            public static int bundleVersionCode { get; set; }
            public static bool forceInternetPermission { get; set; }
            public static bool useCustomKeystore { get; set; }
            public static string keystoreName { get; set; }
            public static string keystorePass { get; set; }
            public static string keyaliasName { get; set; }
            public static string keyaliasPass { get; set; }
        }

        public static class SplashScreen
        {
            public static bool show { get; set; }
        }
    }

    public static class EditorUserBuildSettings
    {
        public static bool buildAppBundle { get; set; }
        public static bool exportAsGoogleAndroidProject { get; set; }
    }

    public class BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public BuildTarget target { get; set; }
        public BuildOptions options { get; set; }
    }

    public static class BuildPipeline
    {
        public static BuildReport BuildPlayer(BuildPlayerOptions options) => null;
    }
}

namespace UnityEditor.Build.Reporting
{
    public class BuildSummary
    {
        public UnityEditor.BuildResult result { get; set; }
        public ulong totalSize { get; set; }
        public TimeSpan totalTime { get; set; }
    }

    public class BuildReport
    {
        public BuildSummary summary { get; set; }
    }
}
