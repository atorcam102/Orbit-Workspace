using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEditor.XR.Management;

namespace Orbit.Editor
{
    public static class OrbitBuild
    {
        private const string Scene = "Assets/Orbit/Scenes/Workspace.unity";
        private const string Apk = "Builds/Android/OrbitWorkspace.apk";

        [MenuItem("Orbit/Build Windows preview")]
        public static void Windows() => BuildWindows("Builds/Windows/OrbitWorkspace.exe");

        // Use an independent PlayerPrefs store. Only this test build contains the virtual mouse.
        public static void VerifyWindows()
        {
            string product = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = "Orbit Desktop Verification";
                BuildWindows("Builds/Check/OrbitCheck.exe", "ORBIT_VERIFY_WINDOWS");
            }
            finally { PlayerSettings.productName = product; }
        }

        private static void BuildWindows(string output, params string[] symbols)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = symbols,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded || !File.Exists(output))
                throw new BuildFailedException($"Windows build failed with {report.summary.totalErrors} errors.");
        }

        [MenuItem("Orbit/Build PICO APK")]
        public static void Android()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the active build target to Android first.");

            OrbitPicoSettings.Prepare();
            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (settings == null || !settings.InitManagerOnStart || settings.Manager == null ||
                settings.Manager.activeLoaders.Count != 1 ||
                !settings.Manager.activeLoaders.Any(loader => loader != null && loader.GetType().Name == "PXR_Loader"))
                throw new BuildFailedException("Use only the PICO XR loader and Initialize XR on Startup for Android.");

            Directory.CreateDirectory(Path.GetDirectoryName(Apk));
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool export = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { Scene },
                    locationPathName = Apk,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded || !File.Exists(Apk))
                    throw new BuildFailedException($"APK build failed with {report.summary.totalErrors} errors.");
                Debug.Log($"Orbit APK built at {Path.GetFullPath(Apk)}");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = export;
            }
        }
    }
}
