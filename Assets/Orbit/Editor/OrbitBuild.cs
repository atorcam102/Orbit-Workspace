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

        [MenuItem("Orbit/Build PICO APK")]
        public static void Android()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch the active build target to Android first.");

            var settings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (settings == null || !settings.InitManagerOnStart || settings.Manager == null ||
                !settings.Manager.activeLoaders.Any(loader => loader != null && loader.GetType().Name == "PXR_Loader"))
                throw new BuildFailedException("Enable the PICO XR loader and Initialize XR on Startup for Android.");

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
