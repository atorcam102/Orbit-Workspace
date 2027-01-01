using System.Collections;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using System.Linq;

namespace Orbit.Tests
{
    public partial class WorkspaceSmokeTests
    {
        private const string SaveKey = "Orbit.Routines.v2";
        private readonly Dictionary<string, string> originals = new Dictionary<string, string>();

        private static IEnumerable<string> ExtraKeys()
        {
            foreach (string key in new[] { "Orbit.Spaces.desktop.v1" })
                foreach (string suffix in new[] { "", ".mirror", ".unreadable" })
                    yield return key + suffix;
            for (int space = 1; space < 8; space++)
            {
                string suffix = ".space" + space;
                foreach (string end in new[] { "", ".mirror", ".unreadable" })
                    yield return "Orbit.Board.v1" + suffix + end;
                for (int i = 0; i < 3; i++)
                {
                    yield return "Orbit.Quick.v1." + (i - 1) + suffix;
                    foreach (string end in new[] { "", ".size", ".unreadable" })
                        yield return "Orbit.BoardPlace.v1.desktop." + i + suffix + end;
                }
            }
        }

        [SetUp]
        public void IsolateLocalState()
        {
            void Backup(string key)
            {
                if (PlayerPrefs.HasKey(key)) originals[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            originals.Clear();
            foreach (string key in ExtraKeys()) Backup(key);
            Backup("Orbit.Ambient.v1");
            Backup("Orbit.Places.desktop.v1");
            Backup("Orbit.Places.desktop.v1.mirror");
            Backup("Orbit.Places.desktop.v1.unreadable");
            Backup("Orbit.Routines.v1");
            Backup(SaveKey);
            Backup(SaveKey + ".mirror");
            Backup(SaveKey + ".unreadable");
            Backup("Orbit.Board.v1.mirror");
            Backup("Orbit.BoardDraft.v1");
            Backup("Orbit.Board.v1");
            Backup("Orbit.Board.v1.unreadable");
            for (int i = -1; i <= 1; ++i)
            {
                Backup("Orbit.Daily.v1." + i);
                Backup("Orbit.Quick.v1." + i);
                Backup("Orbit.BoardPlace.v1.desktop." + (i + 1));
                Backup("Orbit.BoardPlace.v1.desktop." + (i + 1) + ".unreadable");
                Backup("Orbit.BoardPlace.v1.desktop." + (i + 1) + ".size");
                Backup("Orbit.Panel.v1." + i);
                Backup("Orbit.Place.v1.desktop." + (i + 1));
                Backup("Orbit.Place.v1.desktop." + (i + 1) + ".size");
            }
        }

        [TearDown]
        public void RestoreLocalState()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(SaveKey + ".mirror");
            PlayerPrefs.DeleteKey(SaveKey + ".unreadable");
            PlayerPrefs.DeleteKey("Orbit.Board.v1.mirror");
            PlayerPrefs.DeleteKey("Orbit.BoardDraft.v1");
            PlayerPrefs.DeleteKey("Orbit.Board.v1");
            PlayerPrefs.DeleteKey("Orbit.Board.v1.unreadable");
            PlayerPrefs.DeleteKey("Orbit.Places.desktop.v1");
            PlayerPrefs.DeleteKey("Orbit.Places.desktop.v1.mirror");
            PlayerPrefs.DeleteKey("Orbit.Places.desktop.v1.unreadable");
            PlayerPrefs.DeleteKey("Orbit.Routines.v1");
            for (int i = -1; i <= 1; ++i)
            {
                PlayerPrefs.DeleteKey("Orbit.Daily.v1." + i);
                PlayerPrefs.DeleteKey("Orbit.Quick.v1." + i);
                PlayerPrefs.DeleteKey("Orbit.BoardPlace.v1.desktop." + (i + 1));
                PlayerPrefs.DeleteKey("Orbit.BoardPlace.v1.desktop." + (i + 1) + ".unreadable");
                PlayerPrefs.DeleteKey("Orbit.BoardPlace.v1.desktop." + (i + 1) + ".size");
                PlayerPrefs.DeleteKey("Orbit.Panel.v1." + i);
                PlayerPrefs.DeleteKey("Orbit.Place.v1.desktop." + (i + 1));
                PlayerPrefs.DeleteKey("Orbit.Place.v1.desktop." + (i + 1) + ".size");
            }
            foreach (string key in ExtraKeys()) PlayerPrefs.DeleteKey(key);
            foreach (var entry in originals) PlayerPrefs.SetString(entry.Key, entry.Value);
            PlayerPrefs.Save();
        }

        private static void Press(Button button)
        {
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        private static void CaptureWorkspace(string language)
        {
            if (System.Environment.GetEnvironmentVariable("ORBIT_CAPTURE") != "1") return;
            var camera = Camera.main;
            var previous = camera.targetTexture;
            float previousFov = camera.fieldOfView;
            var active = RenderTexture.active;
            bool full = language == "ES" || language == "EN";
            var target = RenderTexture.GetTemporary(full ? 1920 : 1280, full ? 1080 : 720, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(.815f / (1920f / 1080f));
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                System.IO.Directory.CreateDirectory("Logs");
                System.IO.File.WriteAllBytes($"Logs/Orbit-Desktop-{language}.png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previous;
                camera.fieldOfView = previousFov;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }

        private static VisualElement PanelRoot(string name) => GameObject.Find("Orbit Workspace").transform
            .Find(name).GetComponent<UIDocument>().rootVisualElement;

        private static IEnumerator Tap(string id, string panel = "Orbit")
        {
            var target = PanelRoot(panel).Q<Button>(id);
            Assert.IsNotNull(target, panel + "/" + id);
            Assert.IsTrue(target.enabledInHierarchy, id);
            Press(target);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator CreateReorderAndRecoverAPersonalRoutine()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;
            var center = PanelRoot("Orbit");
            CaptureWorkspace("Home");
            yield return Tap("library");
            CaptureWorkspace("Library");
            yield return Tap("create");
            center.Q<TextField>("name").value = "Mañana";
            center.Q<TextField>("step").value = "Prepara el desayuno";
            yield return Tap("cover");
            CaptureWorkspace("Covers");
            yield return Tap("cover-4");
            yield return Tap("duration-5");
            CaptureWorkspace("Editor");
            yield return Tap("add-step");
            yield return Tap("step-keys");
            yield return Tap("key-t");
            yield return Tap("symbols");
            yield return Tap("key-é");
            CaptureWorkspace("Keys");
            yield return Tap("accept-text");
            Assert.That(center.Q<TextField>("step").value, Is.EqualTo("Té"));
            yield return Tap("move-up");
            yield return Tap("save");
            Assert.That(center.Q<Label>(className: "routine-title").text, Is.EqualTo("Mañana"));
            Assert.AreEqual("coffee", center.Q(className: "artwork").resolvedStyle.backgroundImage.texture.name);
            CaptureWorkspace("Coffee");
            Assert.That(center.Q<Label>(className: "instruction").text, Is.EqualTo("Té"));
            yield return Tap("advance");
            yield return Tap("step-timer");
            Assert.That(PanelRoot("Timer A").Q<Label>(className: "clock-title").text, Is.EqualTo("Mañana"));
            yield return Tap("steps");
            CaptureWorkspace("Checklist");
            yield return Tap("check-1");
            yield return Tap("back");
            Assert.IsTrue(center.Q<Label>(className: "eyebrow").ClassListContains("finished"));
            yield return OpenRoutines();
            yield return null;
            yield return null;
            center = PanelRoot("Orbit");
            Assert.That(center.Q<Label>(className: "routine-title").text, Is.EqualTo("Mañana"));
            Assert.IsTrue(center.Q<Label>(className: "eyebrow").ClassListContains("finished"));
            yield return Tap("steps");
            yield return Tap("edit");
            yield return Tap("cover");
            Assert.IsTrue(center.Q<Button>("cover-4").ClassListContains("selected"));
            yield return Tap("cover-0");
            yield return Tap("save");
            Assert.AreEqual("M", center.Q<Label>(className: "initials-large").text);
            CaptureWorkspace("Auto");
            yield return Tap("steps");
            yield return Tap("edit");
            yield return Tap("delete-list");
            yield return Tap("cancel");
            yield return Tap("delete-list");
            yield return Tap("confirm");
            Assert.That(center.Q<Button>("routine-3"), Is.Null);
        }

        [UnityTest]
        public IEnumerator PresetsSettingsAndTaskSwitches()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;
            yield return Tap("presets", "Timer A");
            yield return Tap("tag-3", "Timer A");
            yield return Tap("minutes-5", "Timer A");
            yield return Tap("settings");
            CaptureWorkspace("Settings");
            yield return Tap("sky-1");
            yield return Tap("sound");
            yield return Tap("back");
            yield return Tap("close-presets", "Timer A");
            yield return Tap("library");
            yield return Tap("routine-1");
            yield return Tap("steps");
            yield return Tap("check-2");
            Assert.That(PanelRoot("Orbit").Q<Button>("check-2").ClassListContains("checked"));
            CaptureWorkspace("BagList");
            yield return Tap("back");
            CaptureWorkspace("Bag");
            yield return Tap("library");
            yield return Tap("routine-2");
            yield return Tap("step-timer");
            yield return Tap("toggle", "Timer A");
            yield return Tap("plus", "Timer A");
            CaptureWorkspace("Tidy");
            Assert.That(PanelRoot("Timer A").Q<Label>(className: "digits").text, Does.StartWith("05:").Or.EqualTo("06:00"));
            yield return Tap("settings");
            yield return Tap("sky-2");
            yield return Tap("back");
            CaptureWorkspace("Twilight");
            Assert.That(RenderSettings.skybox.shader.name, Is.EqualTo("Orbit/Twilight"));
        }

        [UnityTest]
        public IEnumerator ResumeStepAndTimerAfterReload()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;
            var center = PanelRoot("Orbit");
            Press(center.Q<Button>("advance"));
            yield return null;
            Press(center.Q<Button>("step-timer"));
            yield return null;
            yield return null;
            var language = center.Q<Button>(className: "language");
            string Language() => center.Q<Button>("language").Q<Label>().text == "EN" ? "ES" : "EN";
            CaptureWorkspace(Language());
            Press(language);
            yield return null;
            yield return null;
            CaptureWorkspace(Language());
            Press(center.Q<Button>("language"));
            yield return null;
            Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"));
            Press(center.Q<Button>("library"));
            yield return null;
            Press(center.Q<Button>("routine-1"));
            yield return null;
            Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("1 / 5"));
            yield return OpenRoutines();
            yield return null;
            yield return null;
            center = PanelRoot("Orbit");
            Press(center.Q<Button>("library"));
            yield return null;
            Assert.IsTrue(center.Q<Button>("routine-1").ClassListContains("selected"));
            Press(center.Q<Button>("routine-0"));
            yield return null;
            Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"));
            Assert.That(PanelRoot("Timer A").Q<Button>("toggle").Q<Label>().text,
                Is.Not.EqualTo(PanelRoot("Timer B").Q<Button>("toggle").Q<Label>().text));
            foreach (var name in new[] { "Timer A", "Orbit", "Timer B" })
            {
                var frame = PanelRoot(name).Q(className: "frame");
                foreach (var button in frame.Query<Button>().ToList())
                {
                    Assert.IsTrue(frame.contentRect.Contains(button.ChangeCoordinatesTo(frame,
                        new Vector2(button.layout.width - 1, button.layout.height - 1))), name + " " + button.text);
                }
            }
        }

#if UNITY_EDITOR
        [Test]
        public void XrSettingsResolveToTheProjectAssets()
        {
            void Check(string key, string path)
            {
                Assert.IsTrue(UnityEditor.EditorBuildSettings.TryGetConfigObject(key, out Object asset), key);
                Assert.AreEqual("Assets/XR/" + path, UnityEditor.AssetDatabase.GetAssetPath(asset), key);
            }

            Check("com.unity.xr.arfoundation.simulation_settings", "Resources/XRSimulationRuntimeSettings.asset");
            Check("com.unity.xr.management.loader_settings", "XRGeneralSettingsPerBuildTarget.asset");
            Check("ByteDance.PICO.XR.Settings", "PICO Settings.asset");
            Check("com.unity.xr.openxr.settings4", "Settings/OpenXR Package Settings.asset");
        }
#endif

        [Test]
        public void PrintedTargetsHaveDistinctReferencesAndKnownDimensions()
        {
            var library = Resources.Load<UnityEngine.XR.ARSubsystems.XRReferenceImageLibrary>("OrbitCards");
            Assert.IsNotNull(library);
            Assert.AreEqual(3, library.count);
            var unique = new HashSet<System.Guid>();
            for (int i = 0; i < library.count; i++)
            {
                var image = library[i];
                Assert.AreEqual("Orbit-" + "AOB"[i], image.name);
                Assert.IsTrue(unique.Add(image.guid) && image.guid != System.Guid.Empty);
                Assert.AreEqual(Vector2.one * .08f, image.size);
                Assert.AreEqual(600, image.texture.width);
                Assert.AreEqual(600, image.texture.height);
                Assert.IsTrue(image.texture.isReadable);
            }
        }

        [UnityTest]
        public IEnumerator RoomAnchorSurvivesDifferentStartingPositionAndYaw()
        {
            yield return OpenRoutines();
            yield return null;
            var assembly = GameObject.Find("Orbit Workspace").GetComponent("Workspace").GetType().Assembly;
            var space = assembly.GetType("Orbit.Runtime.RoomSpace");
            Pose Calibrate(Pose head) => (Pose)space.GetMethod("Calibrate").Invoke(null, new object[] { head.position, head.rotation });
            Pose Raw(Pose pose, Pose origin) => (Pose)space.GetMethod("ToTracking").Invoke(null, new object[] { pose, origin });
            var first = new Pose(new Vector3(3.2f, 1.8f, -2f), Quaternion.Euler(12, -48, 0));
            var second = new Pose(new Vector3(-2, 1.4f, 3f), Quaternion.Euler(-19, 110, 0));
            var start = Calibrate(first);
            var next = Calibrate(second);
            var pin = new Pose(new Vector3(-.84f, 1.2f, 2.15f), Quaternion.Euler(0, -28, 0));
            var saved = Raw(pin, start);
            var restored = saved.GetTransformedBy(next);
            var check = Raw(restored, next);
            Assert.Less(Vector3.Distance(first.GetTransformedBy(start).position, Vector3.up * 1.5f), .0001f);
            Assert.Less(Vector3.Distance(check.position, saved.position), .0001f);
            Assert.Less(Quaternion.Angle(check.rotation, saved.rotation), .1f);
            Assert.Greater(Vector3.Distance(restored.position, pin.position), 1f);
            var behind = new Vector3(3.2f, 1.25f, -4.7f);
            var reach = (Pose)space.GetMethod("InReach").Invoke(null, new object[] { behind, first.position, Quaternion.identity });
            Assert.Less(Vector3.Distance(reach.position, behind), .001f);
            Assert.Less(Vector3.Angle(reach.forward, Vector3.back), .1f);
        }

        [UnityTest]
        public IEnumerator PinGatherReloadAndRelease()
        {
            const string key = "Orbit.Place.v1.desktop.0";
            Vector3 start = new Vector3(-1.11f, 1.57f, 2.12f);
            PlayerPrefs.SetString("Orbit.Daily.v1.-1", JsonUtility.ToJson(start));
            yield return OpenRoutines();
            yield return null;
            yield return null;
            yield return Tap("placement", "Timer A");
            yield return Tap("placement");
            CaptureWorkspace("Places");
            yield return Tap("place-close");
            yield return Tap("resize", "Timer A");
            yield return Tap("pin-here", "Timer A");
            Assert.AreEqual(.62f, GameObject.Find("Timer A").transform.localScale.x * 6f, .001f);
            yield return Tap("focus-a", "Desktop controls");
            Assert.AreEqual(1f, GameObject.Find("Timer A").transform.localScale.x * 6f, .001f);
            yield return Tap("focus-a", "Desktop controls");
            Assert.IsTrue(PlayerPrefs.HasKey(key));
            Assert.IsTrue(PanelRoot("Timer A").Q<Button>("placement").ClassListContains("placed"));
            yield return Tap("reset-layout", "Desktop controls");
            Assert.That(GameObject.Find("Timer A").transform.localPosition, Is.Not.EqualTo(start));
            Assert.IsTrue(PlayerPrefs.HasKey(key), "Gather keeps the saved pose");
            yield return Tap("placement", "Timer A");
            yield return Tap("place-return", "Timer A");
            Assert.That(GameObject.Find("Timer A").transform.localPosition, Is.EqualTo(start));
            yield return OpenRoutines();
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Timer A").transform.localPosition, Is.EqualTo(start));
            yield return Tap("placement", "Timer A");
            Assert.AreEqual(.62f, GameObject.Find("Timer A").transform.localScale.x * 6f, .001f);
            yield return Tap("unpin", "Timer A");
            Assert.IsFalse(PlayerPrefs.HasKey(key));
            yield return Tap("placement", "Timer B");
            yield return Tap("link-card", "Timer B");
            Assert.IsNotNull(GameObject.Find("Preview card B"));
            CaptureWorkspace("Card");
            yield return Tap("placement", "Timer B");
            yield return Tap("unpin", "Timer B");
            Assert.IsNull(GameObject.Find("Preview card B"));
        }

        [UnityTest]
        public IEnumerator MovingCardStaysAboveDockAtMinimumDepthAndAfterResize()
        {
            PlayerPrefs.SetString("Orbit.Daily.v1.0", JsonUtility.ToJson(new Vector3(1.65f, .9f, 1.38f)));
            yield return OpenRoutines();
            yield return null;
            yield return null;
            var camera = Camera.main;
            var center = GameObject.Find("Orbit Workspace").transform.Find("Orbit");
            camera.aspect = 4f / 3;
            yield return null;
            yield return Tap("placement");
            yield return Tap("link-card");
            var tag = GameObject.Find("Preview card O").transform;
            try
            {
                foreach (float aspect in new[] { 4f / 3, 16f / 9, 21f / 9 })
                {
                    camera.aspect = aspect;
                    yield return null;
                    yield return null;
                    foreach (var target in new[] { center, tag })
                    {
                        Vector2 half = target.GetComponent<UIDocument>().worldSpaceSize / 200f;
                        foreach (var sign in new[] { -1f, 1f })
                        {
                            var low = camera.WorldToViewportPoint(target.TransformPoint(sign * half.x, -half.y, 0));
                            var high = camera.WorldToViewportPoint(target.TransformPoint(sign * half.x, half.y, 0));
                            Assert.Greater(low.y, .12f, target.name + " should clear the desktop dock");
                            Assert.Less(high.y, .99f, target.name + " should be within reach");
                            Assert.That(low.x, Is.InRange(.01f, .99f), target.name);
                        }
                    }
                }
            }
            finally { camera.ResetAspect(); }
        }

        [UnityTest]
        public IEnumerator UpgradeOldListsAndDismissAnExpiredClock()
        {
            const string oldKey = "Orbit.Routines.v1";
            const string previous = "{\"selected\":0,\"progress\":[1,5,0],\"spanish\":true," +
                "\"timers\":[{\"minutes\":3,\"remaining\":180,\"due\":1},{\"minutes\":10,\"remaining\":90,\"due\":0}]}";
            PlayerPrefs.SetString(oldKey, previous);
            yield return OpenRoutines();
            yield return null;
            yield return null;
            Assert.AreEqual(previous, PlayerPrefs.GetString(oldKey));
            Assert.IsTrue(PlayerPrefs.HasKey(SaveKey));
            var center = PanelRoot("Orbit");
            var left = PanelRoot("Timer A");
            var right = PanelRoot("Timer B");
            Assert.That(center.Q<Label>(className: "eyebrow").text, Is.EqualTo("PASO 2 / 5"));
            Assert.That(left.Q<Label>(className: "digits").text, Is.EqualTo("00:00"));
            Assert.That(right.Q<Label>(className: "digits").text, Is.EqualTo("01:30"));
            Assert.IsFalse(center.Q<Button>("step-timer").enabledInHierarchy);
            Assert.That(right.Q<Label>(className: "clock-status").text, Is.EqualTo("EN PAUSA"));
            CaptureWorkspace("Expired");
            yield return Tap("toggle", "Timer A");
            Assert.IsTrue(center.Q<Button>("step-timer").enabledInHierarchy);
            yield return Tap("library");
            yield return Tap("routine-1");
            Assert.That(center.Q<Label>(className: "eyebrow").text, Is.EqualTo("COMPLETADO"));
            CaptureWorkspace("Finished");
        }

        [UnityTest]
        public IEnumerator ReturnFromTimerWithoutLosingEditsOrProgress()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;
            var center = PanelRoot("Orbit");
            var left = PanelRoot("Timer A");
            yield return Tap("presets", "Timer A");
            yield return Tap("minutes-25", "Timer A");
            yield return Tap("close-presets", "Timer A");
            yield return Tap("advance");
            yield return Tap("step-timer");
            yield return Tap("library");
            yield return Tap("routine-1");
            yield return Tap("advance");
            CaptureWorkspace("Linked");
            yield return Tap("focus-card", "Desktop controls");
            var dockA = PanelRoot("Desktop controls").Q<Button>("focus-a");
            Assert.That(dockA.Q<Label>().text, Does.Contain("A  0"));
            CaptureWorkspace("Focused");
            yield return Tap("focus-a", "Desktop controls");
            yield return Tap("view-step", "Timer A");
            Assert.IsTrue(center.Q(className: "frame").visible);
            Assert.IsNotNull(center.Q<Button>("step-timer"));
            yield return Tap("advance");
            yield return Tap("view-step", "Timer A");
            Assert.IsTrue(center.Q<Button>("check-1").ClassListContains("selected"));
            Assert.IsTrue(center.Q<Button>("check-1").ClassListContains("checked"));
            yield return Tap("back");
            yield return Tap("library");
            yield return Tap("create");
            center.Q<TextField>("name").value = "My draft";
            Assert.IsFalse(left.Q<Button>("view-step").enabledInHierarchy);
            yield return Tap("back");
            yield return Tap("cancel");
            Assert.That(center.Q<TextField>("name").value, Is.EqualTo("My draft"));
            yield return Tap("back");
            yield return Tap("confirm");
            Assert.IsTrue(left.Q<Button>("view-step").enabledInHierarchy);
            yield return Tap("routine-1");
            Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"));
            yield return Tap("reset", "Timer A");
            Assert.That(left.Q<Label>(className: "digits").text, Is.EqualTo("25:00"));
        }

#if ENABLE_INPUT_SYSTEM
        [UnityTest]
        public IEnumerator MouseCanUseMoveAndRestoreWorldPanels()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;
            // In batch mode there is no focused Game view. Route the virtual mouse
            // there for this test only and keep the project's input settings intact.
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                var surface = GameObject.Find("Orbit Workspace").transform.Find("Orbit");
                var center = PanelRoot("Orbit");
                var frame = center.Q(className: "frame");
                Vector2 Project(VisualElement element)
                {
                    Vector2 offset = element.ChangeCoordinatesTo(frame, element.contentRect.center) - frame.contentRect.center;
                    return Camera.main.WorldToScreenPoint(surface.TransformPoint(new Vector3(offset.x, -offset.y, 0) / 100f));
                }
                IEnumerator Point(Vector2 position, bool pressed = false, float wheel = 0)
                {
                    var value = new MouseState { position = position, scroll = new Vector2(0, wheel),
                        delta = position - mouse.position.ReadValue() };
                    InputSystem.QueueStateEvent(mouse, value.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, pressed));
                    yield return null;
                    yield return null;

                }
                IEnumerator Click(string id, bool dock = false)
                {
                    Vector2 pixel;
                    if (dock)
                    {
                        var hud = PanelRoot("Desktop controls");
                        var point = hud.Q<Button>(id).worldBound.center;
                        pixel = new Vector2(point.x * Screen.width / hud.layout.width,
                            (1 - point.y / hud.layout.height) * Screen.height);
                    }
                    else
                    {
                        var target = center.Q<Button>(id);
                        Assert.IsNotNull(target, "Expected clickable " + id + ", got " +
                            string.Join(", ", center.Query<Button>().ToList().Select(b => b.name)));
                        pixel = Project(target);
                    }
                    yield return Point(pixel);
                    yield return Point(pixel, true);
                    yield return Point(pixel);
                }
                yield return Click("advance");
                Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"), "Click on the central card");
                var home = surface.localPosition;
                yield return Click("library");
                Assert.That(center.Q<Button>("create"), Is.Not.Null, "Header control opens the library");
                Assert.That(surface.localPosition, Is.EqualTo(home), "A header control cannot start a drag");
                yield return Click("routine-1");
                Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("1 / 5"));
                var grab = Project(center.Q(className: "wordmark"));
                yield return Point(grab);
                yield return Point(grab, true);
                var destination = grab + new Vector2(44, -30);
                yield return Point(destination, true);
                yield return Point(destination);
                Assert.That(surface.localPosition.x, Is.GreaterThan(home.x + .01f), "Dragged right");
                Assert.That(surface.localPosition.y, Is.LessThan(home.y - .01f), "Dragged down");
                Assert.That(PlayerPrefs.HasKey("Orbit.Daily.v1.0"));
                yield return Point(Project(center.Q(className: "wordmark")), false, 120);
                Assert.That(surface.localPosition.z, Is.Not.EqualTo(home.z), "Wheel changes distance");
                var moved = surface.localPosition;
                yield return Click("focus-card", true);
                Assert.That(PanelRoot("Timer B").Q(className: "frame").visible, Is.False);
                Assert.That(surface.localPosition.z, Is.LessThan(home.z));
                yield return Click("focus-card", true);
                Assert.That(surface.localPosition, Is.EqualTo(moved));
                yield return Click("reset-layout", true);
                Assert.That(surface.localPosition, Is.EqualTo(home));
                Assert.That(PlayerPrefs.HasKey("Orbit.Daily.v1.0"), Is.False);
                yield return new WaitForFixedUpdate();
                yield return Click("placement");
                yield return Click("link-card");
                var tag = GameObject.Find("Preview card O").transform;
                var marker = (Vector2)Camera.main.WorldToScreenPoint(tag.position);
                var offset = surface.position - tag.position;
                yield return Point(marker);
                yield return Point(marker, true);
                var to = marker + new Vector2(-21, 22);
                yield return Point(to, true);
                yield return Point(to);
                var attached = surface.localPosition;
                Assert.Less(attached.x, home.x - .02f, "The panel follows its card");
                Assert.Less(Vector3.Distance(surface.position - tag.position, offset), .0001f);
                yield return OpenRoutines();
                yield return null;
                yield return null;
                var restored = GameObject.Find("Orbit Workspace").transform.Find("Orbit");
                Assert.Less(Vector3.Distance(attached, restored.localPosition), .0001f);
                Assert.IsNotNull(GameObject.Find("Preview card O"));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editorBehavior;
            }
        }
#endif

        [UnityTest]
        public IEnumerator RayCanReachEachPrimaryButton()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;
            var workspace = GameObject.Find("Orbit Workspace");
            var component = workspace.GetComponent("Workspace");
            var panels = (System.Array)component.GetType().GetField("panels",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(component);
            foreach (object panel in panels)
            {
                var type = panel.GetType();
                var surface = (Transform)type.GetProperty("Surface").GetValue(panel);
                var document = surface.GetComponent<UIDocument>();
                var frame = document.rootVisualElement.Q(className: "frame");
                var primary = frame.Q<Button>(className: "primary");
                Vector2 pixel = primary.ChangeCoordinatesTo(frame, primary.contentRect.center) - frame.contentRect.center;
                var world = surface.TransformPoint(new Vector3(pixel.x, -pixel.y, 0) / 100f);
                var ray = new Ray(world - surface.forward, surface.forward);
                Assert.That(surface.GetComponent<Collider>().Raycast(ray, out var hit, 2f), Is.True, document.name);
                var result = type.GetMethod("ButtonAt").Invoke(panel, new object[] { hit.point });
                Assert.That(result, Is.SameAs(primary), document.name);
            }
        }

        [UnityTest]
        public IEnumerator UnsavedEditorTextReachesBothTools()
        {
            yield return SceneManager.LoadSceneAsync("Developer");
            yield return null;
            yield return null;

            var workspace = GameObject.Find("Orbit Workspace");
            var docs = workspace.GetComponentsInChildren<UIDocument>();
            VisualElement Panel(string name) =>
                docs.Single(d => d.name == name).rootVisualElement;
            var editor = Panel("Beacon.cs").Q<TextField>(className: "code");
            const string marker = "Check orbit hand placement";
            editor.value = "// TODO " + marker;
            yield return null;

            foreach (var tool in new[] { "Terminal", "Orbit" })
            {
                var panel = Panel(tool);
                var field = panel.Q<TextField>(className: "entry");
                field.value = tool == "Terminal" ? "todo" : "review";
                Press(panel.Q<Button>(className: "primary"));
                yield return null;
                Assert.That(field.value, Is.Empty, tool);
                Assert.That(panel.Query<Label>().ToList().Any(l => l.text != null && l.text.Contains(marker)),
                    Is.True, tool + " missed the unsaved edit");
            }
        }

        [UnityTest]
        public IEnumerator DesktopSceneCreatesThreeInteractiveWorldPanels()
        {
            yield return OpenRoutines();
            yield return null;
            yield return null;

            Assert.That(Camera.main, Is.Not.Null);
            Assert.That(RenderSettings.skybox.shader.isSupported, Is.True);
            var workspace = GameObject.Find("Orbit Workspace");
            Assert.That(workspace, Is.Not.Null);
            int worldPanels = 0;
            foreach (var document in workspace.GetComponentsInChildren<UIDocument>())
            {
                if (document.panelSettings.renderMode != PanelRenderMode.WorldSpace) continue;
                var root = document.rootVisualElement;
                if (!root.Q(className: "frame").visible)
                {
                    Assert.That(document.GetComponent<Collider>()?.enabled, Is.Not.True, document.name);
                    continue;
                }
                worldPanels++;
                Assert.That(root.Q<Button>(), Is.Not.Null, document.name);
                Assert.That(root.Q(className: "header").layout.height, Is.GreaterThan(0f));
                Assert.That(document.GetComponent<Collider>(), Is.Not.Null, document.name);
                var center = Camera.main.WorldToViewportPoint(document.transform.position);
                Assert.That(center.z, Is.Positive);
                // Custom layouts can intentionally extend past the current viewport.
                Assert.That(document.transform.localPosition.z, Is.InRange(1.38f, 3.2f));
            }

            Assert.That(worldPanels, Is.EqualTo(3));
            var dock = workspace.transform.Find("Desktop controls").GetComponent<UIDocument>();
            Assert.That(dock.rootVisualElement.Query<Button>().ToList().Count, Is.EqualTo(4));
        }
    }
}
