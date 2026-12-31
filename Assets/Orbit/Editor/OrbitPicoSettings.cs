using ByteDance.PICO.XR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
#endif

namespace Orbit.Editor
{
    // On a fresh Android import the SDK can request its resource before Unity
    // has registered it and recreate it with default (hands off) settings.
    internal sealed class OrbitPicoSettings : IPreprocessBuildWithReport
    {
        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android) Prepare();
        }

        public static void Prepare()
        {
            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64 ||
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
                throw new BuildFailedException("Orbit requires an Android ARM64 IL2CPP player.");

            var config = AssetDatabase.LoadAssetAtPath<PXR_ProjectSetting>("Assets/Resources/PXR_ProjectSetting.asset");
            if (config == null || Resources.Load<PXR_ProjectSetting>("PXR_ProjectSetting") != config)
                throw new BuildFailedException("Unity cannot resolve the Orbit PICO project settings.");
            if (Ready(config)) return;

            config.handTracking = true;
            config.handTrackingSupportType = HandTrackingSupport.HandsOnly;
            config.spatialAnchor = true;
            config.imageTracking = true;
            config.arFoundation = true;
            config.videoSeeThrough = true;
            config.sharedAnchor = false;
            config.openMRC = false;
            config.isDataCollectionDisabled = true;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            if (!Ready(PXR_ProjectSetting.GetProjectConfig()))
                throw new BuildFailedException("The PICO SDK did not retain the required Orbit features.");
            Debug.Log("Restored PICO hand input, room anchors, passthrough and image tracking after import.");
        }

        private static bool Ready(PXR_ProjectSetting config) =>
            config != null && config.handTracking && config.handTrackingSupportType == HandTrackingSupport.HandsOnly &&
            config.spatialAnchor && config.imageTracking && config.arFoundation && config.videoSeeThrough &&
            !config.sharedAnchor && !config.openMRC && config.isDataCollectionDisabled;
    }

#if UNITY_ANDROID
    // Run after the PICO manifest callback (10000). Check what is actually
    // being sent to Gradle even for plain Build Profiles builds.
    internal sealed class OrbitAndroidManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var manifest = new XmlDocument {XmlResolver = null};
            manifest.Load(Path.Combine(path, "src/main/AndroidManifest.xml"));
            var ns = new XmlNamespaceManager(manifest.NameTable);
            ns.AddNamespace("android", "http://schemas.android.com/apk/res/android");
            foreach (string flag in new[] {"use.pxr.sdk", "handtracking", "enable_spatial_anchor",
                         "enable_image_tracking", "enable_vst"})
            {
                if (manifest.SelectSingleNode($"/manifest/application/meta-data[@android:name='{flag}' and @android:value='1']", ns) == null)
                    throw new BuildFailedException($"PICO did not enable {flag} in the generated Android manifest.");
            }
            foreach (string permission in new[] {"HAND_TRACKING", "SPATIAL_DATA"})
            {
                if (manifest.SelectSingleNode($"/manifest/uses-permission[@android:name='com.picovr.permission.{permission}']", ns) == null)
                    throw new BuildFailedException($"Missing PICO {permission} permission in the Android manifest.");
            }
            Debug.Log("Orbit Android manifest verified for hand input, anchors, image tracking and passthrough.");
        }
    }
#endif
}
