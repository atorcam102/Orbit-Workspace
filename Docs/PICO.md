# PICO XR on Android

Orbit uses **PICO XR mode** from the official [PICO Unity SDK for OS 6](https://developer.picoxr.com/document/pico-unity-quickstart/about-the-pico-unity-sdk/). This mode provides PICO hand aim data. The Unity OpenXR package remains available for portability. Only the PICO provider is assigned on Android and the desktop provider list is empty.

## Configuration in source

- [Packages/manifest.json](../Packages/manifest.json) pins [PICO XR 6.3.2](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/package.json) from the official Git repository, XR Management 4.5.4 and [OpenXR 1.19.0](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-xr-openxr). The PICO manifest requires Unity 2022.3.15f1 or newer. The [competition setup guide](https://picospaceprogram.com/setup/unity.md) calls for Unity 6.6. The project targets 6000.6.12f1.
- [XR settings](../Assets/XR) select the Android PXR loader, Unity rendering and multiview. [Player settings](../ProjectSettings/ProjectSettings.asset) select ARM64, IL2CPP, minimum API 29 and the Android `ENABLE_PICO_XR_SDK` define. [PXR project settings](../Assets/Resources/PXR_ProjectSetting.asset) enable hand tracking.
- [Workspace](../Assets/Orbit/Runtime/Workspace.cs) attaches the PICO manager and [hand input](../Assets/Orbit/Runtime/PicoHandInput.cs) only to the Android PICO player. The first valid head position establishes the workspace origin. The right-hand ray uses [PXR_HandTracking.GetAimState](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Runtime/Scripts/Features/PXR_HandTracking.cs). The SDK's coordinate conversions put the ray and head in the same frame.
- An open hand arms the [pinch gesture](../Assets/Orbit/Core/PinchGesture.cs). Pinch and release over the same highlighted button to activate it. A pinch on the panel background captures the hit distance and offset. Holding moves the panel along the ray at that distance. Releasing, pausing or losing tracking ends the grab. The app stores the panel's position locally. No hand samples are saved.

## Check with the PICO Emulator

1. Install matching Unity Android Build Support, SDK, NDK and OpenJDK. Import with Git available and let Unity resolve packages. Check that the PICO package resolves to the pinned revision.
2. Switch Build Profiles to Android. In **PICO → Portal**, verify XR mode, the PICO provider and [hand tracking](https://developer.picoxr.com/document/pico-unity-pico-xr-guide/hand-tracking/). Run Project Validation. Do not select a second Android loader. Confirm emulator ABI, graphics API and Android SDK requirements before building.
3. Build and install the APK. Check stereo rendering and head movement. Aim with an open right hand, look for a mint border, pinch, move and release. Repeat for all three panels. Interrupt tracking during a grab and verify the panel stays put until a new pinch.
4. Restart and confirm positions persist. Check that a button pinch advances exactly one step. Test Room / Sky separately on compatible hardware. Room uses PXR_Manager.EnableVideoSeeThrough and a transparent camera background. The desktop dock is hidden in the PICO player.

## Rebuild the APK

Select **Orbit → Build PICO APK** in the Android editor. The build checks that PICO XR is selected for startup and writes `Builds/Android/OrbitWorkspace.apk`. The app uses the Android Activity entry point required by PICO, with Vulkan and OpenGL ES 3 as in the [PICO XR template](https://github.com/Pico-Developer/PICO-Unity-Project-Templates/blob/main/PICOXR/ProjectSettings/ProjectSettings.asset). The build includes only Workspace.unity. Daily routines do not use a model or request a connection.

For a batch build, close the project in the Editor, set `UNITY_EDITOR` to the full path of Unity.exe and run from the project root in PowerShell.

```powershell
& $env:UNITY_EDITOR -batchmode -quit -projectPath "$PWD" -buildTarget Android -executeMethod Orbit.Editor.OrbitBuild.Android -logFile "$PWD/OrbitBuild.log"
```

## Install on the named emulator

Use the [official PICO CLI emulator guide](https://developer.picoxr.com/document/pico-cli/emulator-guide/) to install the SDK and emulator. Make pico-cli and adb available in PowerShell.

```powershell
pico-cli emulator doctor
pico-cli emulator create --avd OrbitWorkspace
.\Tools\Run-Pico.ps1
```

Create the AVD once. The helper starts it if needed and checks its name before installing or replacing the APK. It will not deploy to a connected phone. See [testing notes](Testing.md) for validation limits.
