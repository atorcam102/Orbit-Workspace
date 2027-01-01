# PICO XR on Android

Orbit uses **PICO XR mode** from the official [PICO Unity SDK for OS 6](https://developer.picoxr.com/document/pico-unity-quickstart/about-the-pico-unity-sdk/). This mode provides PICO hand aim data. The Unity OpenXR package remains available for portability. Only the PICO provider is assigned on Android and the desktop provider list is empty.

## Configuration in source

- [Packages/manifest.json](../Packages/manifest.json) pins [PICO XR 6.3.2](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/package.json) from the official Git repository, XR Management 4.5.4 and [OpenXR 1.19.0](https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/packages-all/pack-safe/com-unity-xr-openxr). The PICO manifest requires Unity 2022.3.15f1 or newer. The [competition setup guide](https://picospaceprogram.com/setup/unity.md) calls for Unity 6.6. The project targets 6000.6.12f1.
- [XR settings](../Assets/XR) select the Android PXR loader, Unity rendering and multiview. [Player settings](../ProjectSettings/ProjectSettings.asset) select ARM64, IL2CPP, minimum API 29 and the Android `ENABLE_PICO_XR_SDK` define. [PXR project settings](../Assets/Resources/PXR_ProjectSetting.asset) enable hand tracking, spatial anchors, image tracking and AR Foundation. The project pins Unity AR Foundation 6.6.2.
- [Workspace](../Assets/Orbit/Runtime/Workspace.cs) attaches the PICO manager and [hand input](../Assets/Orbit/Runtime/PicoHandInput.cs) only to the Android PICO player. The first valid head pose sets the origin. [RoomSpace](../Assets/Orbit/Runtime/RoomSpace.cs) applies the same transform to the eyes, [PICO hand aim ray](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Runtime/Scripts/Features/PXR_HandTracking.cs), image poses and anchor poses.

## Using a simulated hand

In [PICO Emulator](https://developer.picoxr.com/document/pico-unity-quickstart/pico-emulator/) 6.3.1, open the arrow next to the controller at the bottom right and select **Eye Gesture Mode**. Check this menu again after restarting, especially if it shows **Right Controller Mode**. The official CLI calls this mode `eye_hand`. Run `pico-cli emulator input status --format json` to check the mode and active hand. When the system hand tracking notice appears, review it and choose whether to enable the feature. Orbit needs hand tracking for this input path.

With the webcam off, move the mouse until the ring highlights a checkbox, then left-click to toggle it. To simulate a pinch and drag, hold the left button on a clear part of a note, list or timer header for about half a second, move slowly and release. The Home menu stays centered. A quick flick may register as a click. At a fixed viewpoint, [PICO maps mouse input to a plane at a fixed depth](https://developer.picoxr.com/blog/pico-emu-handtrack/).

On the PICO 6.3.1 x86-64 emulator, the SDK reported a computed point and a pressure of 0.6 at rest and 1 while pinching. It did not mark the aiming rotation as valid. [PicoHandInput](../Assets/Orbit/Runtime/PicoHandInput.cs) uses the left-eye view and that point to reconstruct the pointer only for the matching emulator model. [EmulatorHand](../Assets/Orbit/Runtime/EmulatorHand.cs) checks the distance and pressure and uses separate press and release thresholds. On a headset, Orbit requires PICO's valid aim ray. Both paths use the same gesture handling, buttons, local anchor provider and storage.

## Place a panel

Aim with either hand open. A small ring shows the target. Pinch and release on the same highlighted control to activate it. The hand that starts a grab keeps it until release. Losing its tracking cancels the gesture and restores the previous position. Open the hand again before the next pinch. Pinch the header or a blank area to move the panel. On a headset, push or pull your hand to adjust depth. Let go to leave it upright. On the board, choose **Note**, **List** or **Timer**. Type with the on-panel keyboard. The desktop preview also offers a physical text field.

On the board, releasing after a movement of at least 2.5 cm requests a local anchor for a free panel. Dropping the same panel elsewhere in that room keeps the anchor and saves the panel's position and rotation relative to it. This lets you move it again without opening a menu or accumulating anchors. A tap or interrupted grab never writes a new room position. If the reference disappears during a second grab, Orbit keeps the previous saved place. If initial persistence fails, the placement menu reports it and offers a retry.

A green pin indicates that the reference was located. An amber pin can mean that the place is still being located, an operation is pending or the panel was gathered. Open its menu to check the status. On a new launch, Orbit can show the previous position relative to the viewer while waiting for the local PICO anchor. A provisional copy of an automatically placed panel can be moved by pinching. This changes only the preview. It preserves the original room UUID and offset and uses them again when PICO locates the anchor. An explicit lock remains locked. A tracking interruption during a confirmed grab still cancels that grab. Older saves without a usable preview start in the normal layout.

Explicit **Pin here** locks a panel until released. The optional **Routines** workspace uses manual pins only. Routine placements and board placements have separate storage keys. **Release panel** before moving to another room, putting a linked panel away or switching to a printed card.

**Settings → View my room** toggles `PXR_Manager.EnableVideoSeeThrough` with a transparent camera background on compatible hardware. Pinch twice with the same hand in empty space to bring the panels in front of you. This uses the current eye position and heading, keeping the tracking origin and existing links intact. Choose **Return to place** on an individual panel to resume its link.

### A fixed place

Automatic placement and **Pin here** convert the panel pose back to tracking space. [PicoRoomTracking](../Assets/Orbit/Runtime/PicoRoomTracking.cs) uses PICO's [local spatial anchor API](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Runtime/Scripts/Features/PXR_MixedReality.cs) and the [provider started by the loader](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Runtime/Subsystem/PXR_AnchorSubsystem.cs). The app only saves the UUID after creation and persistence succeed. On relaunch it queries that UUID and checks the returned identity before locating the panel. When the original room cannot be located, the panel remains accessible and the pin stays amber.

**Release panel** tries to remove the persisted anchor from the device. If this fails, retry in the original room. **Forget link only** frees the panel in Orbit and leaves the PICO anchor on the device. Orbit does not upload anchors to a cloud service.

### A moving object

Print the [English](Orbit-Cards.pdf) or [Spanish](Orbit-Tarjetas.pdf) A4 sheet at 100%. Measure the illustrated square, which must be **80 × 80 mm**. Choose the letter shown in the pin menu. A belongs to the left slot, O to the center slot and B to the right slot, even if the panel moved. In **Routines**, these are timer A, the guide and timer B. Attach the image to the object and select **Follow card** on the panel. Keep the printed side visible. The panel appears above the tracked image, oriented toward the viewer. If tracking is lost, the panel holds its last pose until the image is reacquired.

Orbit requests spatial data access when you choose card tracking. If access is denied or tracking fails, you can retry or release the panel. The [PICO image tracker](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Runtime/Scripts/Features/PXR_SpatialImageTracking.cs) is configured for moving images. Its [AR Foundation subsystem](https://github.com/Pico-Developer/PICO-Unity-SDK/blob/a4010e79840d27b66e1dc564784217f7a1ea6654/XR/Runtime/Subsystem/PXR_ImageTrackingSubsystem.cs) receives the three distinct, readable 600 × 600 textures in the [reference library](../Assets/Orbit/Resources/OrbitCards.asset). Orbit matches image IDs and uses only poses with active tracking. It stores the association with the printed card. It does not record camera frames, hand samples or photos of objects. The Windows preview uses draggable stand-ins and separate saved links.

## Spatial memory in 0.3.0

- **Proximity.** Open a panel's **… → Remind me**. Choose 1, 2 or 3 metres and save. An unpinned panel requests a pin. [ArrivalGate](../Assets/Orbit/Core/ArrivalGate.cs) waits for a stable crossing and allows 35 cm of movement beyond the threshold before arming another visit. A lost reference suspends the alert. **Preview** changes only the distance input for seven seconds. It never writes an anchor or moves the camera.
- **Find.** Choose **Mark**, adjust the target and save. [SavedPlace](../Assets/Orbit/Runtime/SavedPlace.cs) stores a local PICO anchor identifier on device and a simulated point on desktop. [The guide](../Assets/Orbit/Runtime/BoardFinding.cs) computes direction and range relative to the viewer. If lookup fails it hides the target and waits. A manual mark stays put if the item itself moves.
- **Spaces.** Use the settings next to a space to choose **Use my position** or **Unlink**. Resolved links need 2.3 m between their centers. Walk at least 1.60 m away and return within 1.15 m for about 0.8 seconds. [SpaceVisits](../Assets/Orbit/Core/SpaceVisits.cs) requires a fresh return. Open menus, focused panels and active interactions pause switching. Unavailable coordinates cannot arm a visit.
- **Ambient.** This optional mode uses headset orientation, a hand pointer or a desktop cursor. It does not read eye tracking data. Idle panels fold after four seconds. Turn toward a label briefly or tap it to open it. Distance reminders use their own rules.

## Media and permissions

[Voice notes](../Assets/Orbit/Runtime/VoiceMemo.cs) check the Android microphone permission when **Record** is pressed. After granting permission, press **Record** again to start. Try denial, retry, backgrounding and playback from a placed panel on hardware. The current tests use a generated clip. No microphone was used in those tests.

The [Android photo picker](../Assets/Orbit/Plugins/Android/OrbitPhotoPicker.java) uses [Android's system document picker](https://developer.android.com/training/data-storage/shared/documents-files) for one file. There is no broad photo library permission. Windows uses a native file dialog. [PhotoInfo](../Assets/Orbit/Core/PhotoInfo.cs) accepts JPEG or PNG up to 12 MiB, 8,192 pixels per side and 16,777,216 pixels overall. [PhotoFrame](../Assets/Orbit/Runtime/PhotoFrame.cs) applies orientation and limits the stored copy to a 1,280 pixel long edge. Stored files use generated identifiers under `OrbitMedia` in the app's persistent data directory.

## Setup and device checks

1. Install matching Unity Android Build Support, SDK, NDK and OpenJDK. Import with Git available and let Unity resolve packages. Verify the pinned PICO revision and Android ARM64 support.
2. Switch Build Profiles to Android. In **PICO → Portal**, check XR mode, the PICO provider, [hand tracking](https://developer.picoxr.com/document/pico-unity-pico-xr-guide/hand-tracking/), spatial anchors and moving image tracking. Run Project Validation. Use one Android loader.
3. Build and install the APK. In the [PICO emulator](https://developer.picoxr.com/document/pico-unity-quickstart/pico-emulator/), verify stereo rendering, head movement, simulated pinch, the in-app keyboard and the ability to gather the panels. The desktop dock is hidden.
4. On hardware, create a note, move it and release. Repeat the move in the same room and verify only one anchor is stored. Interrupt a grab and check that the previous pose survives. Restart from another position and heading, check for drift, then gather, return and release it. Also verify the explicit manual lock and the failed-save fallback.
5. Test each printed image in varied lighting. Move the object, cover the marker, then show it again. Check permission denial, retry, pause/resume and the last-card release. Test passthrough separately. Desktop and emulator results cannot establish physical tracking quality.

## Rebuild the APK

Select **Orbit → Build PICO APK** in the Android editor. The build requires ARM64, IL2CPP and exactly one PICO XR startup loader. It writes `Builds/Android/OrbitWorkspace.apk`. The app uses the Android Activity entry point required by PICO, with Vulkan and OpenGL ES 3 as in the [PICO XR template](https://github.com/Pico-Developer/PICO-Unity-Project-Templates/blob/main/PICOXR/ProjectSettings/ProjectSettings.asset). The build includes only Workspace.unity. Daily routines do not use a model or request a connection.

A fresh Android import can recreate the PICO resource before Unity has registered the checked-in settings. This happened in the first clean build, which produced an installable APK with several features off. [OrbitPicoSettings](../Assets/Orbit/Editor/OrbitPicoSettings.cs) restores hands-only aiming, local anchors, AR Foundation, passthrough and image tracking before building. It checks the generated manifest after the PICO build callback. On Windows, run `.\Tools\Test-PicoApk.ps1` with `UNITY_EDITOR` set to inspect the signature, application ID, Unity activity, native libraries and actual manifest after Gradle packaging. The check rejects the original faulty APK. Add `-MatchProject` to check the release version, Android version code and microphone declaration as well. After a successful build, `./Tools/Package-Pico.ps1 -Name Orbit-03-PICO` includes the APK, a [test guide](Try-PICO.txt), captures and SHA-256 sums in a new ZIP under `Builds/`. Choose a fresh name for each build.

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

Use `-Hand left` or `-Hand right` to choose a simulated hand when launching Orbit. Use `-Hand auto` to enter **Eye Gesture Mode** with the current side. Omit the option to leave emulator input alone. Changing the mode requires one running emulator because PICO's input controls are global. Release any active gesture first.

```powershell
.\Tools\Run-Pico.ps1 -Hand left
pico-cli emulator input status --format json
```

If a tap reports `EMULATOR_INPUT_HAND_MISMATCH`, compare `onlineHand` with the hand in your command. On PICO Emulator 6.3.1, the last selected controller determines which simulated hand comes online. To switch manually, choose **Left Controller Mode** or **Right Controller Mode**, then **Eye Gesture Mode**. The launcher checks the resulting mode and side before reporting success.

Create the AVD once. On Windows the script also checks the APK when the Unity Editor or Android SDK is configured. The helper starts the named emulator if needed and verifies its name in ADB. It skips reinstallation if the installed APK matches the local SHA-256 digest. Otherwise it installs with `--replace` to preserve the app's local data and checks the installed file when the emulator provides a digest. It does not deploy to USB devices or accept system notices. See the [testing notes](Testing.md) for validation limits.
