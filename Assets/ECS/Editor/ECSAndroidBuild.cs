using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ECS.EditorTools
{
    /// <summary>
    /// Reproducible Android APK entry point for licensed Unity CI.
    /// Generates the demo scene before building so the repository remains self-contained.
    /// </summary>
    public static class ECSAndroidBuild
    {
        private const string DemoScenePath = "Assets/ECS/Scenes/ECS_Demo.unity";
        private const string OutputPath = "Builds/EarthCivilizationSimulator.apk";

        public static void BuildAndroid()
        {
            ECSDemoSceneBootstrapper.CreateDemoScene();

            if (!File.Exists(DemoScenePath))
                throw new BuildFailedException("Demo scene generation failed: " + DemoScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(DemoScenePath, true)
            };

            PlayerSettings.productName = "Earth Civilization Simulator";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.ecs.earthcivilizationsimulator");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidApiLevel.AndroidApiLevel26;
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;

            string outputDirectory = Path.GetDirectoryName(OutputPath);
            if (!string.IsNullOrEmpty(outputDirectory))
                Directory.CreateDirectory(outputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { DemoScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(
                    "Android build failed. Result: " + report.summary.result +
                    ", errors: " + report.summary.totalErrors);
            Debug.Log("Android APK created: " + Path.GetFullPath(OutputPath));
        }
    }
}