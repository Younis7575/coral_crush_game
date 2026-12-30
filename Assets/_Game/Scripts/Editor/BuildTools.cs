using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EndlessRunner.EditorTools
{
    /// <summary>One click Android builds.</summary>
    public static class BuildTools
    {
        /// <summary>Builds an installable APK signed with the debug key.</summary>
        [MenuItem("Coral Rush/Build Android APK")] public static void BuildApk() => Build("Builds/CoralRush.apk", false);
        /// <summary>Builds a Play Store bundle. Configure a release keystore first.</summary>
        [MenuItem("Coral Rush/Build Play Store Bundle (AAB)")] public static void BuildAab() => Build("Builds/CoralRush.aab", true);

        private static void Build(string path, bool bundle)
        {
            UseInstalledSdk(); Directory.CreateDirectory("Builds"); EditorUserBuildSettings.buildAppBundle = bundle;
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { GameSceneBuilder.ScenePath }, locationPathName = path, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.CompressWithLz4HC });
            Debug.Log("ANDROID BUILD " + r.summary.result + " " + r.summary.totalSize / 1048576 + " MB, errors " + r.summary.totalErrors);
            if (r.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        /// <summary>Falls back to Android Studio's SDK when Unity has none of its own.</summary>
        private static void UseInstalledSdk()
        {
            string sdk = Environment.GetEnvironmentVariable("ANDROID_HOME"); if (string.IsNullOrEmpty(sdk)) sdk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Android/sdk");
            string own = Path.Combine(BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None), "SDK/platform-tools"); if (Directory.Exists(own) || !Directory.Exists(sdk)) return;
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Android.AndroidExternalToolsSettings")).FirstOrDefault(x => x != null); t?.GetProperty("sdkRootPath")?.SetValue(null, sdk);
        }
    }
}
