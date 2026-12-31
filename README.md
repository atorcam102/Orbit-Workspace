# Orbit Workspace

A desktop-first Unity prototype for the PICO Space Program, Track B. Edit one C# scratch file, inspect it in a simulated terminal and ask about it in a floating assistant panel. All three tools share the live editor buffer.

## Run without a headset

1. Install **Unity 6000.6.12f1** in Unity Hub and make Git available on PATH so Unity can fetch the pinned PICO Unity SDK. The desktop scene needs no Android modules, headset, XR runtime, AI account or API keys.
2. Clone `https://github.com/atorcam102/Orbit-Workspace.git`. In Hub, add the folder containing `Assets`, `Packages` and `ProjectSettings`. Allow Package Manager to resolve dependencies on first open.
3. Open [Workspace.unity](Assets/Orbit/Scenes/Workspace.unity) and press **Play**. The bootstrap creates the camera, environment, three world-space documents and desktop dock at runtime. Start with a 16:9 Game view at 1600 × 900 or larger.
4. Type `todo` in Terminal. Edit the TODO comment in Beacon.cs, then send `review` to Orbit. Both tools see unsaved changes. Click **Save** and restart Play mode to check persistence.

| Control | Action |
| --- | --- |
| Drag any title bar | Move that panel in its plane |
| Wheel over a title bar | Change depth |
| Terminal / Editor / Assistant in the dock | Bring one tool forward temporarily. Click it again to return to the saved arrangement |
| Reset layout | Recover all panels, including any moved outside the view |
| Click a text field | Edit, select, copy or paste |
| Save or Ctrl/Cmd+S in the editor | Write Beacon.cs under Unity's `Application.persistentDataPath` |
| Enter or Run / Send | Submit a terminal command or chat prompt |

## What works in the source

| Tool | Scope |
| --- | --- |
| Workspace | Three independent 3D surfaces, dark rounded UI, procedurally shaded twilight sky and perspective grid. The dock is a desktop overlay. |
| Editor | Multiline plain text, live line and character counts, manual UTF-8 save and reopen. One file, up to 32,000 characters. No compilation, highlighting, project access or autosave. |
| Terminal | **Simulated** commands only. Try `help`, `ls`, `cat`, `stats`, `todo`, `echo hello` and `clear`. No OS shell, subprocesses or arbitrary file access. |
| Orbit Demo | **Simulated** replies. Finds the first TODO, counts lines and explains the unchanged starter sample. |
| Orbit Ollama | **Optional model integration** via the local chat API. Each request includes the current prompt and editor text. No prior turns are sent. Responses are displayed as text and never executed. |
| PICO XR | Android targets the PICO Unity SDK in XR mode. Head tracking positions the camera. Aim the right hand at a panel, pinch to move it and release to save its position. This code path awaits emulator testing. Desktop has no XR loader. |

Panel positions persist locally in Unity PlayerPrefs after a drag or depth adjustment. Focus mode is temporary and Reset layout clears the saved positions. Chat history lasts one session. There is no overlap prevention. Use the dock if a panel is obscured. On Windows the default save folder is `%USERPROFILE%\AppData\LocalLow\Albert Torras\Orbit Workspace`. The scratch file is separate from the Unity project.

## Optional local AI

With [Ollama](https://ollama.com/) running on this computer, run `ollama pull qwen2.5-coder:3b`. Alternatively, set **Ollama Model** on the scene's Orbit Workspace object to a locally installed model tag. Click **Demo** to switch modes, then send a message. Click **Ollama** to go back.

The app posts to `http://127.0.0.1:11434/api/chat` only in Ollama mode. Use a local model and avoid pasting secrets. The app does not follow redirects or use a proxy. Connection failures are shown in chat. No environment file is required. See the [Ollama chat API](https://docs.ollama.com/api/chat).

## Development and validation

- [Core](Assets/Orbit/Core) contains the file buffer, simulated tools and HTTP transport without Unity dependencies.
- [Runtime](Assets/Orbit/Runtime) wires the scene, desktop controls and views. [PicoHandInput](Assets/Orbit/Runtime/PicoHandInput.cs) reads PICO hand rays and drives the same bounded panel movement as mouse drags.
- [Resources](Assets/Orbit/Resources) contains UI Toolkit styles, the sky shader and [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono) under the [SIL Open Font License](Docs/JetBrainsMono-OFL.txt).
- [Checks and known gaps](Docs/Testing.md) covers the test commands and the remaining local checks. The initial source was compiled externally against reference assemblies. **Unity import, Play mode, a live model and XR have not been verified.**

## Roadmap

1. Run the desktop smoke test in Unity, check pointer capture and add editing shortcuts.
2. Follow the [PICO integration notes](Docs/PICO.md) to test Android tracking and grabs in the PICO Emulator. Add XR text entry and hand interaction with individual controls.
3. Profile comfort and legibility on a device. Add explicit context selection for AI requests and evaluate a sandboxed project bridge.
