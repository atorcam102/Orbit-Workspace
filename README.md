# Orbit Workspace

[Guía rápida en español](Docs/Inicio-rapido.md) · [PICO XR setup](Docs/PICO.md) · [Test results](Docs/Testing.md)

Follow a routine with your hands free. Keep the next step near you, leave one timer by the mug and take the other to a different task. Orbit is a Unity prototype for PICO Space Program, Track B. The daily workspace works offline in English and Spanish, with no account, model or API keys.

![The iced tea guide between two timers in Unity Play Mode](Docs/Orbit-Desktop.png)

## Try it without a headset

Open the project in Unity **6000.6.12f1** with Git on the PATH. Let Package Manager resolve the dependencies. Open [Workspace.unity](Assets/Orbit/Scenes/Workspace.unity) and press **Play** with a 1600 × 900 Game view. On Windows, **Orbit → Build Windows preview** writes `Builds/Windows/OrbitWorkspace.exe`. Keep the player files beside it.

1. Choose **Iced tea** and press **Done** once. Start the suggested three-minute timer. You can run the second timer independently.
2. Open **Routines** and select **Pack a bag** or **Tidy up**. Open **Steps** to check items in any order. Press the step number on the first timer to return to the step that started it.
3. Choose **Routines → New** or **Steps → Copy** on a built-in routine. Give your list a name, add steps and optionally set a timer for each. Orbit draws a cover from the title. **Cover** also offers six reusable illustrations. You can reorder steps, edit a saved list or delete your own copy.
4. Choose **Settings** for night, dawn or twilight and sound. **ES / EN** changes the controls and built-in instructions. Your own text stays as written.

## Give each panel a place

| Goal | Windows and Unity Editor | PICO XR player |
| --- | --- | --- |
| Move a free panel | Drag the top bar. Scroll over it to adjust depth. | Pinch the bar with your right hand. Move your hand, then release. |
| Change its size | Open the pin icon and choose **Shrink** or **Enlarge**. | Use the same controls with a pinch. |
| Keep it in one place | **Pin here** locks a position in the desktop layout. | **Pin here** asks PICO to persist a local room anchor. |
| Follow something that moves | Choose **Simulate card** and drag the small card below the panel. | Choose **Follow card** and show the matching printed image to the headset. |
| Bring everything back | **Reset layout** in the dock. A shortcut focuses one panel. Click it again or press Esc to return. | Pinch twice in empty space to gather the panels in front of you. |

Gathering the panels keeps existing pins. Open a gathered panel's pin and choose **Return to place** to send it back. **Release panel** detaches it for normal dragging. Free panels keep their desktop layout between sessions.

![A compact pinned timer on the left and a draggable desktop reference card below timer B](Docs/Orbit-Card.png)

For a moving object, attach one of the three [printable cards](Docs/Orbit-Cards.pdf) ([Spanish sheet](Docs/Orbit-Tarjetas.pdf)). A belongs to the left timer, O to the guide and B to the right timer. Print at actual size. The square should measure **80 mm**. The app follows the image while tracked. A hidden image cannot supply a new position. Orbit does not identify arbitrary objects or infer when you finish a task.

## What has been tested

The desktop preview uses a simulated card and a saved local layout. The [Android integration](Docs/PICO.md) uses the official PICO Unity SDK, local anchors, AR Foundation image tracking, hand input and optional passthrough. APK, emulator interaction and physical tracking still require validation. See [test results and reproducible checks](Docs/Testing.md).

- Three five-step examples and up to 12 personal routines of 1–8 steps. A title can use 24 characters and a step can use 72.
- Two 1–99 minute timers use UTC deadlines. They catch up on reopening. Alerts sound only while Orbit is running. Changing the system clock can affect timing.
- Progress, preferences and placement links are local to the app installation. The Editor, Windows player and headset have separate storage.
- The [earlier developer scene](Assets/Orbit/Scenes/Developer.unity) is available separately in the Editor. Its single-file scratchpad, simulated terminal, demo chat and optional Ollama client are excluded from the daily scene. Keep secrets out of the scratchpad.

## Project map

[Core](Assets/Orbit/Core) handles lists, countdowns and gestures. [Runtime](Assets/Orbit/Runtime) builds the world-space UI and handles placement. [Resources](Assets/Orbit/Resources) contains the themes, shaders, illustrations, fonts and reference images. [Artwork and licenses](Docs/Artwork.md) explains how to rebuild the assets.

## Next steps

Validate the APK on the PICO emulator. On a headset, check that anchors return to the same physical spot after relaunch, measure card reacquisition in different lighting and test hand targeting at both panel sizes.
