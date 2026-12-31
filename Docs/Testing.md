# Validation

## Windows results, 31 December 2026

Unity **6000.6.12f1** imported the project on Windows and built the Win64 daily workspace. The [English preview](Orbit-Desktop.png) and the [placement example](Orbit-Card.png) are renders of the world-space UI. The screen-space desktop dock is outside the scene camera. These are desktop views.

| Check | Result and coverage |
| --- | --- |
| [Core runner](../Tools/CoreTests.cs) | 78 checks passed. Routine progress, custom lists, covers, deadlines, pause and resume, pinch gestures, storage, developer tools and HTTP handling. |
| [Print check](../Tools/Artwork/check_cards.py) | Both A4 sheets match the three Unity textures pixel for pixel. Each printed square is 80 mm across at 100% scale. |
| [Unity Play Mode](../Assets/Orbit/Tests/WorkspaceSmokeTests.cs) | 13 tests passed. Both scenes, virtual mouse, focus, depth, card dragging and restore, compact size, saved layouts, 4:3 through 21:9 dock clearance, reference images, anchor transforms, step timers, list edits and migration from earlier saves. |
| [Windows player](../Assets/Orbit/PlayerChecks/WindowsSmoke.cs) | Passed at 1600 × 900 and 1280 × 960. The test drives Unity Input System through a virtual mouse and checks the rendered image for missing panels. It starts both timers, changes language, moves and pins panels, drags cards B and O, releases them and uses the cover chooser. |
| [Simulated device failures](../Assets/Orbit/PlayerChecks/PlacementRecovery.cs) | Passed in the Windows verification player. A test double supplies permission denial, missing tracking, lost and reacquired images, a failed anchor save, a successful anchor lookup and a failed removal. No real device is used by this test. |
| [Android managed code](../Tools/Test-Pico-Managed.ps1) | Roslyn compiled the Android conditional code against the project's imported Unity, PICO and AR Foundation assemblies with warnings treated as errors. This checks C# API compatibility only. |
| PICO emulator and headset | The emulator booted with ARM64 support. APK build, app deployment, live hand input, physical anchors, camera tracking and passthrough remain unverified. |

The Windows production build and all four code checks were repeated from a fresh clone of the [runtime revision](https://github.com/atorcam102/Orbit-Workspace/commit/8a17d998b566780d39ae0535cf1ac27cf9323f47). The Windows import logged stripped AR simulation shader variants. The Orbit scene uses its own lake and twilight shaders. All three panels appeared in the camera renders.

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

1. Build with **Orbit → Build Windows preview**. Use **Routines → New**, type a name and a step, save, quit and relaunch. Make sure a custom cover survives. Test the keyboard page separately from direct typing.
2. Start both timers. Change routines and use the step number to get back. Check pause, sound, dismissal and focus. A clock's manual duration should return after a timed step releases it.
3. Move a panel, change its depth and pin it. Reset the layout, return it to the saved location, restart and release it. Drag a simulated card near the dock. Verify that gathering the panels keeps existing pins.
4. See the [PICO hardware checklist](PICO.md) before treating desktop results as XR validation.
5. The separate Developer scene has its own smoke test for unsaved text. Demo chat and a fake HTTP handler are covered. A live Ollama server was not tested.
