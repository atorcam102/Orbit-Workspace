# Validation

## Windows results, 31 December 2026

A clean GitHub checkout of [b3a3c6f](https://github.com/atorcam102/Orbit-Workspace/commit/b3a3c6f180bf06aaf60d5666ac68d5b3ade3fde0) was imported with Unity **6000.6.12f1**. The regular Win64 player build succeeded. The [English board](Orbit-Board.png), [Spanish launcher](Orbit-Inicio.png) and [Windows verification player](Orbit-Paneles.png) show actual camera renders. The desktop dock is a separate overlay and sits outside the scene camera.

| Check | Result and coverage |
| --- | --- |
| [Core runner](../Tools/CoreTests.cs) | 96 checks passed. Three slots, saved collection, list edits, limits, clocks, routines, gestures, local storage, developer tools and HTTP handling. |
| [Board Play Mode tests](../Assets/Orbit/Tests/BoardSmokeTests.cs) and [existing suite](../Assets/Orbit/Tests/WorkspaceSmokeTests.cs) | 19 tests passed in the clean build. The follow-up registration check brought the suite to 20 passing tests. Coverage includes creation, on-screen keyboard, editing, stored and paused panels, deletion confirmation, multi-page lists, restore, isolated routine pins, language changes, hand-ray targets, four screen edges from 4:3 to 21:9, routine migration and both scenes. |
| [Windows player](../Assets/Orbit/PlayerChecks/WindowsSmoke.cs) | Passed at 1600 × 900 and 1280 × 960. The test drives a virtual mouse and dispatches UI Toolkit keyboard events to the focused text editor. It types accents, submits with Enter, changes the timer, checks the rendered panels, drags, pins, gathers, restores and opens routines. It also checks printed-card simulation. |
| [Simulated device responses](../Assets/Orbit/PlayerChecks/PlacementRecovery.cs) | Passed in both Windows runs. A test double supplies permission failures, image loss and reacquisition, a failed anchor save, a successful lookup and a failed removal. It checks deliberate hand release, re-grabbing, interrupted tracking and reloading the same anchor with a new position and orientation. |
| [Android managed code](../Tools/Test-Pico-Managed.ps1) | Roslyn compiled the Android conditional code against imported Unity, PICO and AR Foundation assemblies with warnings treated as errors. This checks C# API compatibility only. |
| [Print check](../Tools/Artwork/check_cards.py) | Both A4 sheets match the three Unity textures pixel for pixel. Each printed square measures 80 mm at 100% scale. |
| [Portable build](../Tools/Package-Windows.ps1) | The packaging check rejected an older player. The new archive contained 222 files. A separate byte comparison matched every file against the package folder and all player files against the clean build. The test harness is excluded. |
| PICO emulator and headset | The emulator booted with ARM64 support. APK build, app deployment, live hand input, physical anchors, camera tracking and passthrough remain unverified. |

The Windows build logged shader warnings in PICO outline and environment depth resources and in `o_com_shader_code`. Windows rendered Orbit's own panels and backgrounds in both aspect ratios. Inspect graphics and native plugin behavior on PICO before release. The clean import registered the existing AR Foundation simulation settings. The project now includes that reference. An Editor test checks that Unity resolves all four XR configuration keys to their project assets.

## Reproduce the checks

Import the repository once using Unity on Windows. The core runner requires Visual Studio 2022 Build Tools with Roslyn and .NET Framework 4.8. The managed PICO check uses the Unity compiler and references from the Win64 Editor import. In PowerShell, from the project root, run the following.

```powershell
.\Tools\Test-Core.ps1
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

## Manual checks

1. Build with **Orbit → Build Windows preview**. Create a list with five items, check a row and edit it. Add a note, reposition it and start a timer. Quit and reopen. Check all three positions, the checked row and the remaining time. Try the in-app keyboard separately from physical typing.
2. Open **Home** with three visible panels. Put one away, create another of the same kind and retrieve the original after freeing a spot. Confirm deletion only for disposable test data.
3. Switch to **Routines**. Create a custom routine with **Routines → New**, save, quit and relaunch. Check that the custom cover survives. Start both clocks, switch routines and use the step number to get back. Confirm the manual duration returns after releasing the step timer.
4. Move a panel, change depth and pin it. Gather the panels, return it to its saved location and release it. Drag a simulated card near the dock. A board pin and a routine pin should never overwrite each other.
5. Follow the [PICO hardware checklist](PICO.md) before treating desktop results as XR validation.
6. The separate Developer scene has its own smoke test for unsaved text. Demo chat and a fake HTTP handler are covered. A live Ollama server was not tested.
