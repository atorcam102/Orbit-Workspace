# Validation

## Orbit 0.3.0, 1 January 2027

The Unity runtime and tests were checked again in a clean local clone of [8e63ed5](https://github.com/atorcam102/Orbit-Workspace/commit/8e63ed5adb567ac11c1898160a800845a10025e4). Its commit matched GitHub main at the time of the check. The Android and Windows players were built separately with Unity **6000.6.12f1**. The production builds exclude the Windows verification harness.

| Check | Result |
| --- | --- |
| [Core](../Tools/CoreTests.cs) | 171 passed. Includes proximity, directional guidance, space changes, dates, habits, sound and image validation. |
| [Spatial memory](../Assets/Orbit/Tests/SpatialMemoryTests.cs), [widgets](../Assets/Orbit/Tests/WidgetTests.cs) and the existing Play Mode suite | 43 of 43 passed in the development project and again after a clean import. No skips. Simulated camera movement tested entering and leaving a radius, switching on return, and keeping a text editor open. |
| [Windows verification player](../Assets/Orbit/PlayerChecks/WindowsSmoke.cs) | Passed at 1600 × 900 and 1280 × 960 using a virtual mouse and UI Toolkit text events. Includes placing a marker, changing spaces, editing a plan, opening the sample photo, placing a habit on a full board, inspecting a distance reminder and reopening a folded label by hovering. |
| [Android managed code](../Tools/Test-Pico-Managed.ps1) | Roslyn compiled the Android branches against installed Unity, PICO and AR Foundation assemblies with warnings treated as errors. |
| [APK](../Tools/Test-PicoApk.ps1) | Signature, ARM64, Unity Activity, IL2CPP, PICO SDK code 6032, required feature flags and media permissions passed. The release check accepted version 0.3.0, code 3, and rejected the previous 0.2.0 build. |
| [Launcher](../Tools/Test-PicoLauncher.ps1) and [printed targets](../Tools/Artwork/check_cards.py) | Seven simulated launcher checks passed. Both PDFs match the three Unity reference images at 80 mm. |
| [Portable packages](../Tools/Write-OrbitArchive.ps1) | All 226 Windows ZIP entries and all 6 PICO ZIP entries matched their staged files by SHA-256. All 213 Windows runtime files also matched the original player output. The Windows packager rejected a 0.2.0 player. |

### PICO Emulator 6.3.1

The following checks used successive development APKs for 0.3.0. The final signed APK had SHA-256 `1491155546026188d6321c1682b1191aa8af7567118ac84e7f6461de2fb90ab3`. Input used the simulated right hand in Eye Gesture Mode inside the app. The earlier two-hand tests are documented below.

1. Choose **Remind me → 1 m → Preview** on a list. The label folded, reopened with a notice and returned to the original setting. This supplied simulated distances. The Play Mode suite separately moved the camera through the real proximity logic.
2. Place a **Wallet** marker to the left, save it and relaunch the Android app. Selecting Wallet again showed the same [left arrow and 1.9 m range](Orbit-PICO-Guide.png). The item itself was never tracked.
3. Switch spaces, edit a date and return to it after relaunch. The active space, the plan and the pre-existing panels survived. Automatic changes across rooms were checked with a moving Unity camera.
4. Open **Voice**. Android still showed microphone access as ungranted. Unity tested preview, playback, persistence, failed reads and deletion with a synthetic clip.
5. Import a test PNG with the system picker, fill the frame, remove the separate input file and relaunch. The [saved copy and framing](Orbit-PICO-Photo.png) survived. Opening the picker and saving the frame used simulated pinches. Selecting the file inside Android's system window required an Android tap.
6. On the final APK enable **Ambient**, face the groceries and wait. The [side panels folded](Orbit-PICO-Ambient.png). Selecting the recipe reopened it. Ambient was then turned off.

**Still open.** Test the Windows system file chooser manually. Verify microphone capture, real hand targeting, room persistence after a device restart, anchor drift, passthrough and moving printed targets with a physical headset. Closing the Android app is a different test from rebooting the emulator or the headset.

## Orbit 0.2.0, 31 December 2026

The [Win64 package](https://github.com/atorcam102/Orbit-Workspace/commit/58f636057b6b31f746e887af8d257c1a7fd527ed) and [ARM64 IL2CPP APK](https://github.com/atorcam102/Orbit-Workspace/commit/65417734d165004d14b231c36f1d4c390c5eed08) were built with Unity **6000.6.12f1** in separate GitHub checkouts. The later change adds recovery when the PICO provider cannot find the saved room. The [English board](Orbit-Board.png), [Spanish launcher from 0.2.0](https://github.com/atorcam102/Orbit-Workspace/blob/41aba55/Docs/Orbit-Inicio.png) and [Windows verification player](Orbit-Paneles.png) show actual camera renders. The desktop dock is a separate overlay and sits outside the scene camera.

| Check | Result and coverage |
| --- | --- |
| [Core runner](../Tools/CoreTests.cs) | 123 checks passed. Coverage includes templates, reuse, protected exchanges, data recovery, second-precision timers, routines, hand selection, interrupted gestures, developer tools and HTTP handling. |
| [Board Play Mode tests](../Assets/Orbit/Tests/BoardSmokeTests.cs) and [existing suite](../Assets/Orbit/Tests/WorkspaceSmokeTests.cs) | All 33 tests passed in the development project and a separate checkout. The suite checks that the note, list and timer controls remain accessible after reopening a panel between two off-center pins. Additional coverage includes creation, the on-screen keyboard, editing, stored and paused panels, deletion confirmation, multi-page lists, restore, isolated routine pins, language changes, hand-ray targets, four screen edges from 4:3 to 21:9, routine migration and both scenes. |
| [Windows player](../Assets/Orbit/PlayerChecks/WindowsSmoke.cs) | Passed at 1600 × 900 and 1280 × 960. The test drives a virtual mouse and dispatches UI Toolkit keyboard events to the focused text editor. It types accents, submits with Enter, changes the timer, checks the rendered panels, drags, pins, gathers, restores and opens routines. It also checks printed-card simulation. |
| [Simulated device responses](../Assets/Orbit/PlayerChecks/PlacementRecovery.cs) | Passed in both Windows runs. A test double supplies permission failures, image loss and reacquisition, a failed anchor save, a successful lookup and a failed removal. It checks deliberate hand release, re-grabbing, interrupted tracking and reloading the same anchor with a new position and orientation. Gathering after walking and turning uses the new view and preserves the original room reference. A second check reopens a temporary layout using a changed eye origin, moves the provisional panel, then restores the original anchor and offset when tracking returns. |
| [Android managed code](../Tools/Test-Pico-Managed.ps1) | Roslyn compiled the Android conditional code against imported Unity, PICO and AR Foundation assemblies with warnings treated as errors. This checks C# API compatibility only. |
| [Print check](../Tools/Artwork/check_cards.py) | Both A4 sheets match the three Unity textures pixel for pixel. Each printed square measures 80 mm at 100% scale. |
| [Portable build](../Tools/Package-Windows.ps1) | The packaging check rejected an older player. SHA-256 checks matched all 222 archive entries to the portable folder and all 213 player files to the Win64 build. The test harness is excluded. |
| [Android package](../Tools/Test-PicoApk.ps1) | The signed ARM64 APK passed checks for Unity activity, IL2CPP, PICO XR configuration, hands, local anchors, image tracking and passthrough. The installed base APK matched the local file by SHA-256. |
| PICO Emulator 6.3.1 | Android application started on the named x86-64 emulator with ARM64 support. See the input tests below. |
| [PICO launcher](../Tools/Test-PicoLauncher.ps1) | Seven checks passed in PowerShell 7 and Windows PowerShell. They cover keeping input unchanged, selecting the existing hand, entering eye-hand mode, switching sides, multiple emulators, a busy gesture and failure to activate the requested hand. |
| Physical hardware | Pending. Simulated input cannot establish hand accuracy, tracking stability in a real room, printed-image tracking or passthrough. |

Earlier Windows builds logged shader warnings in PICO outline and environment depth resources and in `o_com_shader_code`. Windows rendered Orbit's own panels and backgrounds in both aspect ratios. Graphics and native plugin behavior still need inspection on physical hardware. The initial clean import registered the existing AR Foundation simulation settings. The project now includes that reference. An Editor test checks that Unity resolves all four XR configuration keys to their project assets.

## PICO emulator walkthrough

This 0.2.0 Android test used **PICO XR SDK 6.3.2**, **PICO Emulator 6.3.1** and the right hand in **Eye Gesture Mode** (`eye_hand` in the CLI). PICO CLI dispatched simulated taps and drags to the running APK. The application used its normal PICO input and local anchor code. No camera, physical headset or printed target was involved.

1. Create a list from **Templates → Groceries**. Check Milk and Bread. Create a timer, tap its dial, set **7** seconds and leave it stopped.
2. Enter **Tea at 5** on the in-app keyboard and put the note away. Bring it back from **Saved**. Move the timer down with a pinch.
3. Start the timer, tick Eggs and drag the list upward. The timer reaches zero while the list moves. The alert stays above the cards. Dismiss it.
4. Force-stop just the Android application, then relaunch it in the same emulator. The two moved panels return to their saved places with green pins. The list still reads **3 / 4**, the note is visible and the timer is ready for seven seconds.

After relaunch, we also selected **Eye Gesture Mode** in the emulator window. A mouse click on **Fruit** completed the list and exposed **Use again**. Another click restored the previous state. A rapid mouse drag registered as a click. The successful panel moves in the walkthrough used a simulated pinch held for about 420 ms before moving.

We tested the **simulated left hand** separately. PICO initially reported `EMULATOR_INPUT_HAND_MISMATCH` with the right hand online. After switching to the left controller and back to eye-hand mode, `onlineHand` reported `left`. A pinch checked **Fruit**, another unchecked it, and the same hand opened and closed the Home menu. In a separate drag we raised the timer, brought it back to its starting point and released it. Screenshots during the gesture showed the timer moving independently of the list and note. Switching sides and then launching with `-Hand auto` preserved the running process and the board.

![The Android APK after relaunch on the PICO emulator](Orbit-PICO.png)

The installed base APK and the local APK used in that walkthrough both had SHA-256 `4940df89f49cc1d864982caf463007da94204f2c78f26a734a3f27b5c5fc42d1`. A matching digest identifies the build used for testing.

### Recovery and limitations

- An earlier run exposed a partial overlap when restoring the note beside an off-center list. The updated APK found room for a compact note, preserving both other panels. The Play Mode suite checks the projected corners, hand targets and reload.
- Restarting the app and restarting the entire emulator are different tests. During an earlier recording the Windows emulator process exited while Orbit was reopening. After a full restart the PICO provider reported zero anchors. The saved text, check marks and timer remained. In the updated APK we moved the amber timer, closed Orbit and confirmed its approximate position after relaunch. Reacquisition of the original reference after an outage is covered with a simulated provider. Real room persistence still needs a headset.
- Android logged a missing `com.google.android.play.core.assetpacks.AssetPackManager` class at startup. This build ships as one APK without separate asset packs. The application continued through the walkthrough.
- Initial tests also recovered a partially typed note after closing the Android app. Real hand tracking and print-target detection still need physical testing.

## Reproduce the checks

Import the repository once using Unity on Windows. The core runner requires Visual Studio 2022 Build Tools with Roslyn and .NET Framework 4.8. The managed PICO check uses the Unity compiler and references from the Win64 Editor import. In PowerShell, from the project root, run the following.

```powershell
.\Tools\Test-Core.ps1
.\Tools\Test-PicoLauncher.ps1
.\Tools\Test-Pico-Managed.ps1
```

Open **Window → General → Test Runner → PlayMode** and run the entire suite with graphics enabled. To save renders under `Logs/`, set `ORBIT_CAPTURE=1` before launching Unity. Alternatively, close the Editor and set `UNITY_EDITOR` to the full path of Unity.exe.

```powershell
$env:ORBIT_CAPTURE = '1'
& $env:UNITY_EDITOR -batchmode -projectPath "$PWD" -buildTarget Win64 -runTests -testPlatform PlayMode -testResults "$PWD/Logs/PlayMode.xml" -logFile "$PWD/Logs/PlayMode.log"
```

Wait for the test process to exit before using the same project in another Unity process. Review the XML pass count and Editor log. The tests temporarily isolate and then restore the Editor's Orbit preferences.

```powershell
.\Tools\Test-Windows.ps1
```

The Windows script builds a dedicated verification player in `Builds/Check` and runs it twice. It uses its own product name, independent preferences and a compile-time flag. The regular player and APK exclude this harness. Files named `Logs/Orbit-Win-*.png` show the camera output. For a hidden window the harness explicitly requests an offscreen UI repaint. The screen-space dock is exercised by pointer input, independently of those images.

Build the regular players separately with the Orbit menu. After building, the following commands validate and package the files. Each name must be unused. The PICO packager takes an optional `-Apk` for a separate Android checkout. The Windows packager accepts `-PlayerDirectory` for a separate Win64 build.

```powershell
.\Tools\Test-PicoApk.ps1 -MatchProject
.\Tools\Package-Pico.ps1 -Name Orbit-03-PICO
.\Tools\Package-Windows.ps1 -Name Orbit-03-Windows
```

## Manual checks

1. Build with **Orbit → Build Windows preview**. Create a list with five items, check a row and edit it. Add a note, reposition it and start a timer. Quit and reopen. Check all three positions, the checked row and the remaining time. Try the in-app keyboard separately from physical typing.
2. Open **Home** with three visible panels. Put one away, create another of the same kind and retrieve the original after freeing a spot. Confirm deletion only for disposable test data.
3. Switch to **Routines**. Create a custom routine with **Routines → New**, save, quit and relaunch. Check that the custom cover survives. Start both clocks, switch routines and use the step number to get back. Confirm the manual duration returns after releasing the step timer.
4. Move a panel, change depth and pin it. Gather the panels, return it to its saved location and release it. Drag a simulated card near the dock. A board pin and a routine pin should never overwrite each other.
5. Follow the [PICO hardware checklist](PICO.md) before treating desktop results as XR validation.
6. The separate Developer scene has its own smoke test for unsaved text. Demo chat and a fake HTTP handler are covered. A live Ollama server was not tested.
