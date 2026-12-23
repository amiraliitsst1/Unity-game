using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IranHighway.EditorTools
{
    /// <summary>
    /// Command line entry points used by GitHub Actions (GameCI):
    ///   Unity -batchmode -quit -projectPath . -executeMethod IranHighway.EditorTools.BuildScript.BuildApk
    ///   Unity -batchmode -quit -projectPath . -executeMethod IranHighway.EditorTools.BuildScript.BuildAab
    /// Signing data is read from environment variables only (see README).
    /// </summary>
    public static class BuildScript
    {
        const string OutputDir = "Builds/Android";

        public static void BuildApk()
        {
            Build(false);
        }

        public static void BuildAab()
        {
            Build(true);
        }

        static void Build(bool appBundle)
        {
            ProjectSetup.EnsureProject(false);
            ApplySigningFromEnvironment();

            Directory.CreateDirectory(OutputDir);
            string ext = appBundle ? ".aab" : ".apk";
            string output = Path.Combine(OutputDir, "IranHighway-v" + PlayerSettings.bundleVersion + ext);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = appBundle ? BuildOptions.None : BuildOptions.None
            };

            EditorUserBuildSettings.buildAppBundle = appBundle;
            if (appBundle) EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log("[BuildScript] Result: " + summary.result + " size: " + summary.totalSize +
                      " time: " + summary.totalTime + " output: " + output);

            if (summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw new Exception("Android build failed: " + summary.result);
            }
        }

        static void ApplySigningFromEnvironment()
        {
            string keystorePath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            string keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            string aliasName = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            string aliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");

            if (string.IsNullOrEmpty(keystorePath) || string.IsNullOrEmpty(keystorePass) ||
                string.IsNullOrEmpty(aliasName) || string.IsNullOrEmpty(aliasPass))
            {
                Debug.Log("[BuildScript] No keystore secrets set. Using Unity debug signing.");
                PlayerSettings.Android.useCustomKeystore = false;
                return;
            }

            if (!File.Exists(keystorePath))
            {
                Debug.LogWarning("[BuildScript] Keystore file not found: " + keystorePath);
                PlayerSettings.Android.useCustomKeystore = false;
                return;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = aliasName;
            PlayerSettings.Android.keyaliasPass = aliasPass;
            Debug.Log("[BuildScript] Custom keystore configured.");
        }
    }
}
