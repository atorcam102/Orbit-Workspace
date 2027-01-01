#if ORBIT_VERIFY_WINDOWS && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections;
using System.IO;
using Orbit.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Orbit.PlayerChecks
{
    // Compiled exclusively by OrbitBuild.VerifyWindows. Exercises the shipped input module.
    internal sealed class WindowsSmoke : MonoBehaviour
    {
        private Transform workspace;
        private Mouse mouse;
        private const string Dock = "Desktop controls";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Configure()
        {
            if (Application.productName != "Orbit Desktop Verification")
            {
                Debug.LogError("Refusing to run the Windows checks against regular player data.");
                Application.Quit(1);
                return;
            }
            Application.logMessageReceived += (_, _, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                    Application.Quit(1);
            };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            PlayerPrefs.SetString("Orbit.Routines.v2", JsonUtility.ToJson(new RoutineState { spanish = true }));
            PlayerPrefs.DeleteKey("Orbit.Spaces.desktop.v1");
            PlayerPrefs.DeleteKey("Orbit.Spaces.desktop.v1.mirror");
            PlayerPrefs.DeleteKey("Orbit.Places.desktop.v1");
            PlayerPrefs.DeleteKey("Orbit.Places.desktop.v1.mirror");
            PlayerPrefs.DeleteKey("Orbit.Ambient.v1");
            PlayerPrefs.DeleteKey("Orbit.Board.v1.space2");
            PlayerPrefs.DeleteKey("Orbit.Board.v1.space2.mirror");
            PlayerPrefs.DeleteKey("Orbit.Board.v1");
            PlayerPrefs.DeleteKey("Orbit.Board.v1.mirror");
            PlayerPrefs.DeleteKey("Orbit.BoardDraft.v1");
            for (int i = 0; i < 3; i++)
            {
                PlayerPrefs.DeleteKey("Orbit.Daily.v1." + (i - 1));
                PlayerPrefs.DeleteKey("Orbit.Quick.v1." + (i - 1));
                PlayerPrefs.DeleteKey("Orbit.BoardPlace.v1.desktop." + i);
                PlayerPrefs.DeleteKey("Orbit.BoardPlace.v1.desktop." + i + ".size");
                var key = "Orbit.Place.v1.desktop." + i;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.DeleteKey(key + ".size");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Windows smoke test").AddComponent<WindowsSmoke>();

        private UIDocument Doc(string panel) => workspace.Find(panel).GetComponent<UIDocument>();
        private VisualElement Root(string panel) => Doc(panel).rootVisualElement;

        private static void Check(bool success, string detail)
        {
            if (!success) throw new System.InvalidOperationException(detail);
        }

        private Vector2 Project(VisualElement element, string panel)
        {
            if (panel == Dock)
            {
                var bounds = Root(panel).worldBound;
                var point = element.worldBound.center;
                return new Vector2(point.x * Screen.width / bounds.width, Screen.height * (1 - point.y / bounds.height));
            }
            var frame = Root(panel).Q(className: "frame");
            var offset = element.ChangeCoordinatesTo(frame, element.contentRect.center) - frame.contentRect.center;
            var world = workspace.Find(panel).TransformPoint(new Vector3(offset.x, -offset.y, 0) / 100);
            return Camera.main.WorldToScreenPoint(world);
        }

        private IEnumerator Point(Vector2 position, bool pressed = false, float wheel = 0)
        {
            var value = new MouseState { position = position, scroll = new Vector2(0, wheel),
                delta = position - mouse.position.ReadValue() };
            InputSystem.QueueStateEvent(mouse, value.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, pressed));
            yield return null;
            yield return null;
        }

        private IEnumerator Click(string id, string panel = "Orbit")
        {
            var button = Root(panel).Q<Button>(id);
            Check(button != null && button.enabledInHierarchy, "Unavailable control " + panel + "/" + id);
            var point = Project(button, panel);
            yield return Point(point);
            yield return Point(point, true);
            yield return Point(point);
            yield return new WaitForFixedUpdate();
        }

        private IEnumerator Drag(Vector2 start, Vector2 delta)
        {
            yield return Point(start);
            yield return Point(start, true);
            yield return Point(start + delta, true);
            yield return Point(start + delta);
            yield return new WaitForFixedUpdate();
        }

        private IEnumerator Capture(string label)
        {
            // A hidden window can skip UI repaints. Request an offscreen UI update before
            // rendering the scene camera. The separate screen-space dock is tested by clicks.
            int width = Screen.width, height = Screen.height;
            var settings = Doc("Orbit").panelSettings;
            var camera = Camera.main;
            var previous = RenderTexture.active;
            var ui = RenderTexture.GetTemporary(width, height, 24);
            var target = RenderTexture.GetTemporary(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                settings.targetTexture = ui;
                yield return null;
                yield return null;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                var logs = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Logs"));
                Directory.CreateDirectory(logs);
                File.WriteAllBytes(Path.Combine(logs, $"Orbit-Win-{width}x{height}-{label}.png"), image.EncodeToPNG());
                if (label == "Home" || label == "Board")
                {
                    // In the default night scene only the UI has bright white text in every third.
                    var pixels = image.GetPixels32();
                    int[] bright = new int[3];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var c = pixels[i];
                        if (c.r > 210 && c.g > 210 && c.b > 210) bright[(i % width) * 3 / width]++;
                    }
                    Check(System.Array.TrueForAll(bright, n => n > 100), "Missing panel in Windows camera render.");
                }
            }
            finally
            {
                camera.targetTexture = null;
                settings.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(ui);
                Destroy(image);
            }
            yield return null;
        }

        private IEnumerator BoardInteraction()
        {
            const string Menu = "Launcher", Center = "Panel 1", Left = "Panel 0", Right = "Panel 2";
            // Send keyboard events to the actual focused element in this hidden window.
            // A virtual InputSystem device alone does not provide window text events.
            void TypeKey(VisualElement target, char character, KeyCode key = KeyCode.None)
            {
                var raw = new Event {type = EventType.KeyDown, character = character, keyCode = key};
                using (var down = KeyDownEvent.GetPooled(raw))
                {
                    down.target = target;
                    target.SendEvent(down);
                }
            }
            IEnumerator TypeLine(string text, string button = "save-text")
            {
                yield return null;
                var field = Root(Menu).Q<TextField>("board-input");
                Check(field != null, "Missing input for " + text);
                var focused = field.focusController.focusedElement as VisualElement;
                Check(focused != null && (focused == field || field.Contains(focused)),
                    "Editor did not focus the text field. Focus is " + focused);
                var editor = field.textEdition as VisualElement;
                Check(editor != null && field.Contains(editor), "No editable text element.");
                foreach (var ch in text) TypeKey(editor, ch);
                yield return null;
                yield return null;
                Check(field.value == text, "Typing failed for " + text + " (received " + field.value + ").");
                if (button != null) yield return Click(button, Menu);
                else
                {
                    TypeKey(editor, '\n', KeyCode.Return);
                    yield return null;
                    yield return null;
                }
            }

            yield return Capture("Start");
            yield return Click("new-list", Menu);
            yield return TypeLine("Pan de masa madre", "another-item");
            yield return TypeLine("Tomates", "another-item");
            yield return TypeLine("Aceite de oliva", "another-item");
            yield return TypeLine("Café", null);
            yield return Click("item-1", Center);
            Check(Root(Center).Q<Button>("item-1").ClassListContains("checked"), "List toggle failed.");
            yield return Click("actions", Center);
            yield return Click("change-text", Menu);
            yield return TypeLine("La compra");
            yield return Click("new-panel", Dock);
            yield return Click("new-note", Menu);
            yield return TypeLine("Acuérdate de llevar las llaves.", null);
            Check(Root(Left).Q<Label>("note-text")?.text == "Acuérdate de llevar las llaves.", "Note entry failed.");
            yield return Click("create", Left);
            yield return Click("new-timer", Menu);
            yield return Click("set-duration", Right);
            yield return Click("num-3", Menu);
            yield return Click("num-0", Menu);
            yield return Click("duration-save", Menu);
            Check(Root(Right).Q<Label>(className: "digits").text == "00:30", "Custom timer did not apply.");
            yield return Click("duration-10", Right);
            yield return Click("actions", Right);
            yield return Click("change-text", Menu);
            yield return TypeLine("Horno");
            yield return Click("toggle", Right);
            Check(Root(Right).Q<Button>("toggle").Q<Label>().text == "Pausa", "Timer did not start.");
            yield return Point(Vector2.zero);
            yield return Capture("Board");
            var panel = workspace.Find(Left);
            var home = panel.localPosition;
            var title = Root(Left).Q<Label>(className: "panel-title");
            yield return Drag(Project(title, Left), new Vector2(30, 55));
            Check(panel.localPosition.y > home.y + .01f, "Note did not move.");
            yield return Point(Project(title, Left), false, 120);
            Check(PlayerPrefs.HasKey("Orbit.Quick.v1.-1") && Mathf.Abs(home.z - panel.localPosition.z) > .01f,
                "Note position and depth not saved.");
            yield return Click("placement", Left);
            yield return Click("pin-here", Left);
            Check(PlayerPrefs.HasKey("Orbit.BoardPlace.v1.desktop.0"), "Note pin missing.");
            yield return Click("show-1", Dock);
            Check(!Root(Right).Q(className: "frame").visible, "Card focus failed.");
            yield return Click("show-1", Dock);
            yield return Click("gather", Dock);
            yield return Click("placement", Left);
            yield return Click("place-return", Left);
            Check(panel.localPosition.y > home.y + .01f, "Gather lost the note placement.");
            yield return Click("placement", Left);
            yield return Click("unpin", Left);
            yield return Click("toggle", Right);
            yield return Click("actions", Right);
            yield return Click("put-away", Menu);
            yield return Click("new-panel", Dock);
            yield return Click("stored", Menu);
            yield return Click("restore-0", Menu);
            Check(Root(Right).Q<Button>("toggle").Q<Label>().text == "Seguir", "Stored timer did not resume paused.");
            yield return Click("new-panel", Dock);
            yield return Click("board-language", Menu);
            yield return Click("close-home", Menu);
            yield return Click("gather", Dock);
            yield return Point(Vector2.zero);
            yield return Capture("English");
            yield return Click("new-panel", Dock);
            yield return Click("board-language", Menu);

            // Exercise the new pages with real desktop hit tests. Never open a native picker or microphone.
            yield return Click("voice", Menu);
            Check(Root(Menu).Q<Button>("record") != null, "Missing Record in the voice studio.");
            yield return Click("go-back", Menu);
            yield return Click("find", Menu);
            yield return Click("mark-keys", Menu);
            yield return Click("mark-nearer", Menu);
            yield return Click("save-mark", Menu);
            yield return new WaitForSecondsRealtime(.32f);
            Check(Root(Menu).Q<Label>(className: "guide-range").text.Contains(" m"), "Missing live distance.");
            yield return Click("go-back", Menu);
            yield return Click("go-back", Menu);
            yield return Click("spaces", Menu);
            yield return Click("open-space-2", Menu);
            yield return Click("today", Right);
            yield return TypeLine("Café con Sam");
            yield return Click("create", Right);
            yield return Click("widgets", Menu);
            yield return Capture("Widgets");
            yield return Click("widget-photo", Menu);
            yield return Click("sample-photo", Menu);
            Check(Root(Menu).Q<Image>("preview-photo")?.image != null, "Photo preview failed.");
            yield return Click("go-back", Menu);
            yield return Click("go-back", Menu);
            yield return Click("widget-habit", Menu);
            yield return TypeLine("Leer 10 min");
            yield return Click("swap-1", Menu);
            yield return Click("habit-toggle", Center);
            Check(Root(Center).Q<Label>(className: "habit-count").text == "1", "Habit check-in failed.");
            yield return Click("actions", Left);
            yield return Click("proximity", Menu);
            yield return Click("radius-2", Menu);
            yield return Click("go-back", Menu);
            yield return Click("go-back", Menu);
            yield return Click("create", Center);
            yield return Click("board-settings", Menu);
            yield return Click("ambient", Menu);
            yield return Click("go-back", Menu);
            yield return Click("close-home", Menu);
            yield return Point(Vector2.zero);
            yield return new WaitForSecondsRealtime(4.65f);
            var chip = Root(Center).Q<Button>("expand");
            Check(chip != null, "Ambient panel failed to fold.");
            yield return Capture("Ambient");
            yield return Point(Project(chip, Center));
            yield return new WaitForSecondsRealtime(.75f);
            Check(Root(Center).Q<Button>("expand") == null, "Hover failed to reopen a panel.");
            yield return Click("create", Center);
            yield return Click("board-settings", Menu);
            yield return Click("ambient", Menu);
            yield return Click("go-back", Menu);
            yield return Click("spaces", Menu);
            yield return Click("open-space-0", Menu);
            Check(Root(Left).Q<Label>("note-text")?.text == "Acuérdate de llevar las llaves.", "Space lost its note.");
            yield return Click("create", Center);
        }

        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            workspace = GameObject.Find("Orbit Workspace").transform;
            yield return new WaitForSecondsRealtime(.6f);
            // A real mouse moving over another window can otherwise interrupt a
            // scripted click. Ignore its events in this verification player only.
            foreach (var device in InputSystem.devices)
                if (device is Mouse && device.native)
                    InputSystem.DisableDevice(device, keepSendingEvents: true);
            mouse = InputSystem.AddDevice<Mouse>();
            yield return null;
            yield return null;
            yield return BoardInteraction();
            yield return Click("open-routines", "Launcher");
            var center = Root("Orbit");
            var guide = workspace.Find("Orbit");
            var home = guide.localPosition;
            yield return Capture("Home");
            yield return Click("advance");
            yield return Click("step-timer");
            yield return Click("toggle", "Timer B");
            foreach (var panel in new[] { "Timer A", "Timer B" })
                Check(Root(panel).Q<Button>("toggle").Q<Label>().text == "Pausa", panel + " did not start.");
            yield return Click("language");
            yield return Capture("Timers");
            yield return Click("focus-card", Dock);
            Check(!Root("Timer B").Q(className: "frame").visible, "Could not focus on the routine.");
            yield return Click("focus-card", Dock);
            yield return Click("library");
            yield return Click("routine-1");
            var title = center.Q(className: "wordmark");
            yield return Drag(Project(title, "Orbit"), new Vector2(60, -45));
            Check(guide.localPosition.x > home.x + .01f, "Header drag failed.");
            yield return Point(Project(title, "Orbit"), false, 120);
            Check(Mathf.Abs(guide.localPosition.z - home.z) > .01f, "Depth adjustment failed.");
            yield return Click("reset-layout", Dock);
            Check(guide.localPosition == home, "Could not restore the layout.");
            yield return Click("placement", "Timer A");
            yield return Click("resize", "Timer A");
            yield return Click("pin-here", "Timer A");
            Check(PlayerPrefs.HasKey("Orbit.Place.v1.desktop.0"), "Position was not saved.");
            foreach (string code in new[] { "B", "O" })
            {
                string panel = code == "B" ? "Timer B" : "Orbit";
                yield return Click("placement", panel);
                yield return Click("link-card", panel);
                var marker = workspace.Find("Preview card " + code);
                var surface = workspace.Find(panel);
                var before = surface.localPosition;
                yield return Drag(Camera.main.WorldToScreenPoint(marker.position), new Vector2(-14, 50));
                Check(surface.localPosition.y > before.y + .01f, "Card " + code + " did not move its panel.");
                yield return Capture("Card-" + code);
                yield return Click("placement", panel);
                yield return Click("unpin", panel);
                Check(marker == null, "Preview survived release.");
            }
            yield return Click("reset-layout", Dock);
            yield return Click("library");
            yield return Click("create");
            yield return Click("cover");
            yield return Click("cover-5");
            Check(center.Q<Button>("cover") != null, "Cover picker did not return to the editor.");
            PlacementRecovery.Check(Doc("Orbit").panelSettings);
            Debug.Log($"Orbit Windows PASS {Screen.width}x{Screen.height}");
            Application.Quit(0);
        }
    }
}
#endif
