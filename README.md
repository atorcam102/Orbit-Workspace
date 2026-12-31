# Orbit Workspace

[Guía en español](Docs/Inicio-rapido.md) · [PICO XR setup](Docs/PICO.md) · [Test results](Docs/Testing.md)

Leave a reminder by the door, tick off a shopping list and keep an oven timer in sight. Orbit gives you three movable panels for any mix of notes, lists and timers. It works offline in English and Spanish. No account, AI model or API key is required.

![A reminder, groceries and an oven timer in the Unity desktop preview](Docs/Orbit-Board.png)

Orbit is a **Unity prototype for PICO Space Program, Track B**. Windows supports mouse and keyboard. The Android player includes PICO hand input, room anchors and optional image tracking. The APK runs on PICO Emulator 6.3.1. We tested pinching and moving panels with [each simulated hand](Docs/PICO.md#install-on-the-named-emulator). Physical headset testing is pending.

![The PICO emulator after restarting Orbit. The list still has three checked items.](Docs/Orbit-PICO.png)

*PICO Emulator, after an app restart.* The shopping list and timer have green pins. The note was brought back from **Saved**. See [the emulator walkthrough and its limits](Docs/Testing.md#pico-emulator-walkthrough).

## Try it without a headset

Open the project with **Unity 6000.6.12f1** and Git on your PATH. Let Package Manager fetch the pinned packages on first import. Open [Workspace.unity](Assets/Orbit/Scenes/Workspace.unity) and press **Play**. A 1600 × 900 Game view works well. On Windows, **Orbit → Build Windows preview** writes `Builds/Windows/OrbitWorkspace.exe`. Keep the player files beside it. To bundle the Windows player, Spanish guide and optional printable cards, run `./Tools/Package-Windows.ps1` in PowerShell. Use `-Name Orbit-Preview` to choose another folder and ZIP name.

![Three choices on the first launch](Docs/Orbit-Create.png)

1. Choose **Note**, type a reminder and press Enter or **Done**. Drag its top bar and scroll over the bar to adjust distance. Close Orbit and reopen it to check the saved position.
2. Select **+ → List**. Enter the first item, choose **Another** for each extra item, then **Done**. You can also start from **Templates** to get groceries, a leaving-home checklist or a packing list without typing. Click a row to check it off. Its pencil lets you change or remove it. Select **Use again** on a completed list to clear its check marks while keeping edits and placement.
3. Choose **+ → Timer**. Select 5, 10 or 25 minutes, or tap the dial to enter minutes and seconds. Use **230** for 2 minutes and 30 seconds. Start, pause, resume or reset the timer. Use **… → Rename** to label a timer or list.
4. Choose a panel in the lower bar to focus it. Select it again or press Esc to see all panels. At three visible panels, the Orbit icon opens **Home**. Use **… → Put away for later** to free a spot, then **Saved** to bring it back. When full, select **Saved**, choose a panel, then tap the one to put away. The incoming panel keeps that spot and size. Pinned panels and active timers are protected. Release a pin or pause the timer before exchanging it.

On an empty board the default positions are center, left and right. You can have three of the same kind. The collection holds up to **48 panels** in total. Notes hold 140 characters. Lists hold 32 items of up to 36 characters each. Custom names hold 24 characters.

## Give each panel a place

New and retrieved panels try the clearest available position in front of you. If a normal panel would cover another one, Orbit can open the incoming panel at compact size. Existing panels keep their places. Use the pin menu to enlarge it again or **Gather** to bring panels back into view.

| Goal | Windows and Unity Editor | PICO XR player |
| --- | --- | --- |
| Move and remember | Drag the top bar. Orbit saves the position locally. | Pinch with either hand and move. Releasing after a deliberate move requests a local anchor. Move again with the same gesture. |
| Lock the panel | The pin menu offers **Pin here** and **Release panel**. | An explicit pin locks the panel until released. An automatic pin can still move in the same room. |
| Change size | Choose **Shrink** or **Enlarge** from the pin menu. | Use the same controls with a pinch. |
| Follow a printed image | **Simulate card** shows a draggable stand-in below the panel. The PC camera stays off. | Release an existing anchor, choose **Follow card** and show the matching image. |
| Find your panels | **Gather** resets free panels and temporarily brings pinned ones back. | Pinch twice in empty space with the same hand. Open the pin menu to return a gathered panel to its saved place. |

An amber pin can mean PICO is still looking for a saved place. Open its menu to check. Until the room is located, an automatically placed panel can use an approximate position relative to you. Moving that copy keeps the original physical reference intact. A green pin indicates that the reference was located.

The optional [printable cards](Docs/Orbit-Cards.pdf) ([Spanish sheet](Docs/Orbit-Tarjetas.pdf)) use the initial slots **A** on the left, **O** in the center and **B** on the right. Use the letter shown by the pin menu. Print at actual size. The square should measure **80 mm**. The app can follow a visible reference image. It cannot recognize an arbitrary object by appearance.

## Other tools and limits

- **Routines** opens the earlier guided workspace with two independent timers. Try **Iced tea**, **Pack a bag** or **Tidy up**. From the guide, use **Routines → New** or **Steps → Copy** for up to 12 personal routines of 1–8 steps. An automatic cover uses the title. Six illustrations are optional. The back arrow on the guide returns to your panels.
- **Settings** controls sound and three backgrounds. **ES / EN** changes the controls and built-in content. Your own text stays as written.
- Board timers run for 1 second to 99 minutes 59 seconds using UTC deadlines. Routine timers use whole minutes. They catch up on reopening. A brief visual alert identifies the timer even when muted, without closing an open draft. Alerts only work inside Orbit. Changing the system clock can affect timing.
- The board and routines have separate saved content and layouts. Preferences are shared. Each save writes a second copy of the current board and routines in Unity PlayerPrefs. Orbit can repair a damaged entry while the other copy remains readable. Both copies live in the same local store and reflect deletions. Interrupted note, title and list edits reopen as a draft. **Done** commits the text, and **Back** discards it. The Editor, Windows player and headset use separate storage. Avoid putting secrets in local notes.
- The [earlier developer scene](Assets/Orbit/Scenes/Developer.unity) is available separately in the Editor. Its scratchpad, simulated terminal, demo chat and optional Ollama client are excluded from the main scene.

## Project map

[Core](Assets/Orbit/Core) handles the board, lists, countdowns and gestures. [Runtime](Assets/Orbit/Runtime) builds the world-space UI and handles placement. [Resources](Assets/Orbit/Resources) contains the themes, shaders, illustrations, fonts and reference images. [Artwork and licenses](Docs/Artwork.md) explains how to rebuild the assets.

## Next steps

On a physical headset, check that anchors return to the same physical spot after relaunch, measure card reacquisition in different lighting and test hand targeting at both panel sizes.
