# Orbit Workspace

[Guía en español](Docs/Inicio-rapido.md) · [PICO XR setup](Docs/PICO.md) · [Test results](Docs/Testing.md)

Orbit remembers where you put things. Mark the shelf where you left your wallet, keep a timer beside the recipe and let a shopping list open when you come back. Each space has up to three visible panels. Everything runs locally in English or Spanish, without an account, AI model or API key.

![A calendar, reading habit and clock in the Unity desktop preview](Docs/Orbit-Day.png)

**Orbit Workspace 0.3.0** is a Unity project for PICO Space Program, Track B. The Windows preview uses a mouse and keyboard. The Android APK uses the PICO Unity SDK for hand input and local anchors. We tested the app in **PICO Emulator 6.3.1** with simulated hands. Physical headset testing is pending.

## A one-minute tour

1. Open **Spaces → Kitchen**. Check Tea on the shopping list, start the timer and move its top bar. Open **… → Remind me → 1 m → Preview** on the list. Watch it fold and reopen as the simulated distance changes. Preview leaves the saved pin untouched.
2. Open **Home → Find → Wallet**. Move the marker to one side and save it. A live arrow and distance point back to the marked spot. If you move the wallet, update its mark. Orbit stores the location you entered and does not identify objects by sight.
3. Switch to **Desk** and add a plan to today's date. Return to **Kitchen**. The groceries keep their check marks and the timer continues in the other space.
4. Enable **Ambient** in **Settings** and close the menu. Leave a panel alone for four seconds. Hover on Windows or turn your head toward it on PICO to reopen it. You can also tap the label.

| A saved location after relaunch | Kitchen in Ambient mode | A local photo inside a panel |
| --- | --- | --- |
| ![Wallet mark 1.9 metres to the left](Docs/Orbit-PICO-Guide.png) | ![Open list between a folded timer and recipe](Docs/Orbit-PICO-Ambient.png) | ![An imported coffee illustration alongside tea and groceries](Docs/Orbit-PICO-Photo.png) |

*Captures from the running Android app in PICO Emulator.* [Try the APK](Docs/Try-PICO.txt) · [See exactly what was tested](Docs/Testing.md)

## Try it without a headset

Open the project with **Unity 6000.6.12f1** and Git on your PATH. Let Package Manager fetch the pinned packages on first import. Open [Workspace.unity](Assets/Orbit/Scenes/Workspace.unity) and press **Play**. A 1600 × 900 Game view works well. On Windows, **Orbit → Build Windows preview** writes `Builds/Windows/OrbitWorkspace.exe`. Keep the player files beside it. To bundle the Windows player, Spanish guide and optional printable cards, run `./Tools/Package-Windows.ps1` in PowerShell. Use `-Name Orbit-Preview` to choose another folder and ZIP name.

![Orbit Home with Note, List, Timer, Spaces, Find and Widgets](Docs/Orbit-Create.png)

1. Choose **Note**, type a reminder and press Enter or **Done**. Drag its top bar and scroll over the bar to adjust distance. Close Orbit and reopen it to check the saved position.
2. Select **+ → List**. Enter the first item, choose **Another** for each extra item, then **Done**. You can also start from **Templates** to get groceries, a leaving-home checklist or a packing list without typing. Click a row to check it off. Its pencil lets you change or remove it. Select **Use again** on a completed list to clear its check marks while keeping edits and placement.
3. Choose **+ → Timer**. Select 5, 10 or 25 minutes, or tap the dial to enter minutes and seconds. Use **230** for 2 minutes and 30 seconds. Start, pause, resume or reset the timer. Use **… → Rename** to label a timer or list.
4. Choose a panel in the lower bar to focus it. Select it again or press Esc to see all panels. At three visible panels, the Orbit icon opens **Home**. Use **… → Put away for later** to free a spot, then **Saved** to bring it back. When full, select **Saved**, choose a panel, then tap the one to put away. The incoming panel keeps that spot and size. Pinned panels and active timers are protected. Release a pin or pause the timer before exchanging it.

On an empty board the default positions are center, left and right. You can have three of the same kind. Each space holds up to **48 panels**, including those in Saved. Notes hold 140 characters. Lists hold 32 items of up to 36 characters each. Custom names hold 24 characters.

## Spaces and everyday tools

**Spaces** keeps your original Home board and adds editable Kitchen, Desk and Bedroom examples. Create up to four additional spaces. Each has its own pins, positions, panel collection and timers. Use a space's settings to link it to a spot on a headset. Returning to that spot can switch spaces while the board is open. Menus and drafts stay in place. Desktop positions are simulated.

**Widgets** adds a clock with a daily alarm, a monthly calendar, a habit tracker, a photo frame, voice notes and a customizable timer. If the board is full, Orbit saves the new widget before you choose a panel to put away. An active timer or a pin protects the panel from replacement.

- **Clock, calendar and habit** use the device's local date. A placed clock can alert across spaces while Orbit is open during the selected minute. Stored clocks are silent. Select a date to edit one short plan. The habit shows a seven-day history and a streak.
- **Photo** offers a built-in example and a system file picker for one JPEG or PNG up to 12 MiB. Orbit keeps a resized copy. **Voice** records up to 30 seconds after an explicit tap and microphone permission. Listen before saving. These files stay in the app's local storage. Putting a panel away keeps its copy. Deleting the panel removes the copy.
- **Remind me** pins a panel and lets you choose 1, 2 or 3 metres. A reminder needs a located reference and the active board. It takes precedence over Ambient. **Find** keeps up to twelve separate marks across all spaces.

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

## Build for PICO

Follow the [SDK and emulator setup](Docs/PICO.md). With Android Build Support installed, switch the active target to Android and select **Orbit → Build PICO APK**. Use `./Tools/Run-Pico.ps1 -Hand auto` with the named emulator. To package a matching signed APK, reviewer guide and emulator captures in PowerShell, run `./Tools/Package-Pico.ps1`. Both distribution scripts write a SHA-256 manifest and check every file inside the ZIP. Generated players stay in the ignored `Builds/` directory.

## Other tools and limits

- **Routines** opens the earlier guided workspace with two independent timers. Try **Iced tea**, **Pack a bag** or **Tidy up**. From the guide, use **Routines → New** or **Steps → Copy** for up to 12 personal routines of 1–8 steps. An automatic cover uses the title. Six illustrations are optional. The back arrow on the guide returns to your panels.
- **Settings** controls sound and three backgrounds. **ES / EN** changes the controls and built-in content. Your own text stays as written.
- Board timers run for 1 second to 99 minutes 59 seconds using UTC deadlines. Routine timers use whole minutes. They catch up on reopening. A brief visual alert identifies the timer even when muted, without closing an open draft. Alerts only work inside Orbit. Changing the system clock can affect timing.
- The board and routines have separate saved content and layouts. Preferences are shared. Each save writes a second copy of the current board and routines in Unity PlayerPrefs. Orbit can repair a damaged entry while the other copy remains readable. Both copies live in the same local store and reflect deletions. Interrupted note, title and list edits reopen as a draft. **Done** commits the text, and **Back** discards it. The Editor, Windows player and headset use separate storage. Avoid putting secrets in local notes.
- The [earlier developer scene](Assets/Orbit/Scenes/Developer.unity) is available separately in the Editor. Its scratchpad, simulated terminal, demo chat and optional Ollama client are excluded from the main scene.

## Project map

[Core](Assets/Orbit/Core) handles the board, lists, countdowns and gestures. [Runtime](Assets/Orbit/Runtime) builds the world-space UI and handles placement. [Resources](Assets/Orbit/Resources) contains the themes, shaders, illustrations, fonts and reference images. [Artwork and licenses](Docs/Artwork.md) explains how to rebuild the assets.

## Next steps

Test room relocalization across restarts, space changes, real microphone input, printed-card tracking in different lighting and hand targeting at both panel sizes on a physical headset. The Windows file dialog still needs a manual check.
