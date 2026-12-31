# PICO OS 6 integration boundary

The prototype targets the [PICO Space Program Unity track](https://picospaceprogram.com/setup/unity.md). That track specifies Unity 6.6 for PICO OS 6. The current source targets immersive **Unity OpenXR** mode. A Shared Space port would require separate design and SDK work.

| Component | Decision and evidence |
| --- | --- |
| Unity | [6000.6.12f1](https://services.api.unity.com/unity/editor/release/v1/releases?version=6000.6.12f1) is the editor pin. The UI uses [world-space UI Toolkit](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/uielements/uie-support-for-runtime-ui/world-space-ui/create) and [Panel Input Configuration](https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/uielements/uie-support-for-runtime-ui/world-space-ui/panel-input-configuration). |
| OpenXR | [Unity lists 1.19.0 for 6000.6](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-xr-openxr). The manifest requests this version. No loader is enabled on desktop. |
| PICO Unity SDK | The official [XR package manifest](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/package.json) identifies `com.bytedance.pico.xr` 6.3.2 and a minimum Unity version of 2022.3.15f1. The SDK includes [Android OpenXR features](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Editor/PXR_OpenXRFeatureSet.cs). It stays optional for desktop. |

These checks establish published version requirements only. The exact package combination still needs Unity import, project validation and an emulator run. No Android APK or hardware compatibility is claimed.

## Next integration pass

1. Keep the desktop scene as a baseline. Install Android Build Support with the matching SDK, NDK and OpenJDK for Unity 6.6. Use the [PICO Unity SDK guide](https://developer.picoxr.com/document/pico-unity-quickstart/about-the-pico-unity-sdk/) and [Unity OpenXR tutorial](https://developer.picoxr.com/document/pico-unity-openxr-guide/unity-tutorial-start-openxr-project/) for OS 6.
2. In the XR development branch use Package Manager's **Install package from git URL** with the pinned official XR package below. Review transitive dependencies and the generated lock file. The older PICO Unity Integration SDK is outside this target.

   ```text
   https://github.com/Pico-Developer/PICO-Unity-SDK.git?path=/XR#a4010e79840d27b66e1dc564784217f7a1ea6654
   ```

3. Switch the build profile to Android. Select Unity OpenXR mode through PICO's setup flow, enable the Android OpenXR provider and run project validation. Verify graphics API, Android API level, native libraries and ABI against the target emulator release.
4. Replace the desktop camera creation in `Workspace` with an XR Origin and its tracked camera. Keep one main camera. Move dock controls into the world. Map tracked rays to UI Toolkit pointer events, convert grab poses to workspace-local coordinates for `SpatialPanel.MoveTo` and add a text-entry strategy.
5. Build and install on the standalone PICO Emulator. Verify both eyes, text readability, stable head-relative scale, pointer focus, release and recovery. The procedural sky is a desktop effect and still needs stereo validation. Loopback refers to the emulator or headset on Android, so use Demo mode until a separate model connection is designed.
