using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RelicStack.Tools
{
    /// Builds the run scene for macOS, iOS and Android.
    /// Menu: Relic Stack > Build ... App. Batch: -executeMethod RelicStack.Tools.RelicStackBuild.BuildMacApp
    /// (or BuildIOSApp, BuildAndroidApp).
    public static class RelicStackBuild
    {
        private const string Scene = "Assets/Scenes/Run.unity";
        private const string MacPath = "Builds/macOS/RelicStack.app";
        private const string IOSPath = "Builds/iOS";
        private const string AndroidPath = "Builds/Android/RelicStack.apk";

        // Placeholder until a real bundle id is chosen. Change it before publishing.
        private const string MobileIdentifier = "com.DefaultCompany.RelicStack";

        [MenuItem("Relic Stack/Build macOS App")]
        public static void BuildMacApp() => Build(BuildTarget.StandaloneOSX, MacPath);

        [MenuItem("Relic Stack/Build iOS App")]
        public static void BuildIOSApp() => Build(BuildTarget.iOS, IOSPath);

        [MenuItem("Relic Stack/Build Android App")]
        public static void BuildAndroidApp() => Build(BuildTarget.Android, AndroidPath);

        private static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (target == BuildTarget.iOS || target == BuildTarget.Android) SetMobileIdentifier(target);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Relic Stack: built " + path + " (" + summary.totalSize + " bytes)");
                // Only quit in batch mode. From the menu, the editor stays open.
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("Relic Stack: " + target + " build failed with result " + summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void SetMobileIdentifier(BuildTarget target)
        {
            NamedBuildTarget named = target == BuildTarget.iOS ? NamedBuildTarget.iOS : NamedBuildTarget.Android;
            if (string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(named)))
            {
                PlayerSettings.SetApplicationIdentifier(named, MobileIdentifier);
            }
        }
    }
}
