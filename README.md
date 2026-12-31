# Orbit Workspace

Follow a short routine, put a timer beside each task and pick up where you left off. This Unity prototype for PICO Space Program Track B runs the daily workspace locally without an account, AI model or API keys.

![Unity Play Mode showing the iced tea routine and two floating countdowns](Docs/Orbit-Desktop.png)

## Try it in a minute

1. Open **Iced tea**. Put the first floating timer beside your mug. Advance to step two and start A for three minutes. The second timer can run independently.
2. Switch to **Pack a bag** or **Tidy up**. Mark a step done. Return to the tea and check your place. **Back** undoes a step, including the last one. **Start again** resets only a completed routine.
3. Close and reopen Orbit. Each routine keeps its own progress. A running timer uses a UTC deadline and catches up on reopening. **ES / EN** changes the language of the routine and timer controls.
4. Adjust a stopped timer in one-minute steps (1–99 minutes). Pause, resume or reset it independently. The examples suggest the default three and ten minutes. Adjusted durations stay in effect until changed.

## Run without a headset

Install Unity **6000.6.12f1** with Git on PATH. Clone [Orbit Workspace](https://github.com/atorcam102/Orbit-Workspace), open the project and allow Unity Package Manager to resolve dependencies. Open [Workspace.unity](Assets/Orbit/Scenes/Workspace.unity) and press Play. Start with a 1600 × 900 Game view.

On Windows, select **Orbit → Build Windows preview**. Run `Builds/Windows/OrbitWorkspace.exe` with the generated player files beside it. The desktop preview includes the same routines and a dock for layout controls.

| Desktop control | Action |
| --- | --- |
| Click a button | Change step, routine, language or timer |
| Drag a title bar | Move that panel |
| Wheel over a title bar | Change depth |
| Click a dock shortcut twice | Focus a panel, then return it |
| Reset layout | Restore all three default positions |

## PICO XR

The [Android build](Assets/Orbit/Editor/OrbitBuild.cs) targets the official PICO Unity SDK in XR mode. Aim the right hand, pinch a highlighted control and release to activate it. Pinch a panel away from its controls to move it. **Room** requests passthrough on compatible devices. **Sky** returns to the virtual background. See the [build and emulator guide](Docs/PICO.md) and [validation record](Docs/Testing.md) for what has been tested.

## Scope and limitations

- The three five-step routines are built in. Users choose each step manually. The app does not detect objects or infer task completion.
- Positions are local to the workspace origin. They are not physical room anchors. A timer expires visually in the app. It has no background notification or sound. Changing the system clock can affect running timers. Do not rely on this prototype for critical timing.
- The [original developer scene](Assets/Orbit/Scenes/Developer.unity) remains available separately in the Editor. It contains a single-file C# scratchpad, simulated terminal, demo chat and optional local Ollama integration. It is excluded from the Orbit APK build. Never put secrets in the scratchpad.
- [Core](Assets/Orbit/Core) contains the routine state, timers and pinch state machine. [Runtime](Assets/Orbit/Runtime) creates the 3D surfaces and controls. [Resources](Assets/Orbit/Resources) includes a twilight sky and JetBrains Mono under the [SIL Open Font License](Docs/JetBrainsMono-OFL.txt).

## Roadmap

Test legibility and hand targeting on hardware, add user-defined routines and evaluate persistent room anchors. Check timer visibility from different angles before expanding the feature set.
