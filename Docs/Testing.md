# Validation

## Unity 6000.6.12f1 on Windows

The Win64 import, four Play Mode tests and standalone Windows build passed on 2026-12-31. The [preview](Orbit-Desktop.png) is a render from the Unity Play Mode camera. It excludes the screen-space desktop dock. It is not a headset or emulator capture.

The tests load both scenes, send targeted button events, switch routines, restore a running timer after reloading the scene and check that rays hit all three primary controls. The developer scene test checks that both legacy tools receive unsaved edits. These tests do not exercise physical hand tracking.

Set `ORBIT_CAPTURE=1` for the Play Mode run to save the English and Spanish renders under `Logs/`.

## Checks performed outside the Unity Editor

| Check | Result |
| --- | --- |
| Windows core runner | 42 checks passed, covering routine progress, timer deadlines, pause and resume, pinch gestures, storage, demo tools and HTTP handling. |
| Roslyn C# 9 | Runtime sources and Play Mode test source compiled with warnings as errors using .NET Standard 2.1 references, UnityEngine.Modules 6000.6.12 from the BepInEx NuGet feed, and Unity's test framework and NUnit sources/references for the test. |
| Android conditional code | Roslyn compiled the adapter against the pinned SDK's hand API source and hand data types, with test substitutes for native calls, settings and the manager. This is a signature check only. |
| Direct3D shader check | Windows SDK FXC compiled the vertex and pixel entry points for mono and stereo instancing against Unity 6000.6.12f1's built-in shader includes. This checks HLSL only, outside ShaderLab. |
| Unity, Android, PICO, live Ollama | The PICO emulator booted with ARM64 support. APK testing is separate from the external compiler checks. Physical hardware and live Ollama remain untested. |

The external Unity reference package exposes some non-public APIs. The panel settings used by the project were checked against Unity's public documentation. External compilation does not validate Unity's assembly boundaries, serialized assets, player stripping, package resolution or graphics output. The reference DLLs and build products are excluded from the repository.

## Repeat the core checks

On Windows with Visual Studio 2022 Build Tools (Roslyn) and .NET Framework 4.8, run from the project root in PowerShell.

```powershell
.\Tools\Test-Core.ps1
```

The runner compiles the core and [test cases](../Tools/CoreTests.cs) in a temporary location. It uses an isolated folder for save tests and does not connect to a model.

## Verify locally with Unity 6.6

1. Let Package Manager resolve the project. Review the generated lock file and any migrated settings before committing them. Check Console for import, shader, USS and script errors.
2. Open **Window → General → Test Runner → PlayMode** and run `DesktopSceneCreatesThreeInteractiveWorldPanels` with graphics enabled. It loads the scene by name, checks the camera and sky, looks for three world documents with colliders and buttons, and counts the dock buttons.
3. Enter Play mode manually. At 16:9 and 4:3 check that no panel hides another in the default arrangement. Drag all three headers, wheel over a header and start both timers. Click a dock tool twice and check that positions are restored. Restart Play mode to check persistence, then use Reset layout and restart to verify the default positions return. Check normal editing and panel dragging do not interfere.
4. Open Developer.unity for the separate legacy tests. Change the sample TODO, try `cat`, `stats` and `review`, save, restart and verify the edit. Try `cat ../.env` and expect “Unknown command”. Check a blank saved file stays blank.
5. Check the Demo mode completely offline. With a local model installed, switch to Ollama and ask about a recent edit. Stop the server to check error recovery and switch back to Demo. The automated HTTP test uses a fake handler and does not validate the live API.
6. Build a desktop player and repeat the interaction checks outside the Editor. Verify UI text, font, panel picking, the sky shader and the save location. Only then proceed to [Android and PICO](PICO.md).
