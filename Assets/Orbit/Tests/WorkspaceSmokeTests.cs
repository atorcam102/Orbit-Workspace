using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using System.Linq;

namespace Orbit.Tests
{
    public class WorkspaceSmokeTests
    {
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
            const string key = "Orbit.Routines.v2";
            bool existed = PlayerPrefs.HasKey(key);
            string original = PlayerPrefs.GetString(key);
            PlayerPrefs.SetString(key, "");
            try
            {
                yield return SceneManager.LoadSceneAsync("Workspace");
                yield return null;
                yield return null;
                var center = PanelRoot("Orbit");
                CaptureWorkspace("Home");
                yield return Tap("library");
                CaptureWorkspace("Library");
                yield return Tap("create");
                center.Q<TextField>("name").value = "Mañana";
                center.Q<TextField>("step").value = "Prepara el desayuno";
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
                Assert.That(center.Q<Label>(className: "instruction").text, Is.EqualTo("Té"));
                yield return Tap("advance");
                yield return Tap("step-timer");
                Assert.That(PanelRoot("Timer A").Q<Label>(className: "clock-title").text, Is.EqualTo("Mañana"));
                yield return Tap("steps");
                CaptureWorkspace("Checklist");
                yield return Tap("check-1");
                yield return Tap("back");
                Assert.IsTrue(center.Q<Label>(className: "eyebrow").ClassListContains("finished"));
                yield return SceneManager.LoadSceneAsync("Workspace");
                yield return null;
                yield return null;
                center = PanelRoot("Orbit");
                Assert.That(center.Q<Label>(className: "routine-title").text, Is.EqualTo("Mañana"));
                Assert.IsTrue(center.Q<Label>(className: "eyebrow").ClassListContains("finished"));
                yield return Tap("steps");
                yield return Tap("edit");
                yield return Tap("delete-list");
                yield return Tap("cancel");
                yield return Tap("delete-list");
                yield return Tap("confirm");
                Assert.That(center.Q<Button>("routine-3"), Is.Null);
            }
            finally
            {
                if (existed) PlayerPrefs.SetString(key, original);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator PresetsSettingsAndTaskSwitches()
        {
            const string key = "Orbit.Routines.v2";
            bool existed = PlayerPrefs.HasKey(key);
            string original = PlayerPrefs.GetString(key);
            PlayerPrefs.SetString(key, "");
            try
            {
                yield return SceneManager.LoadSceneAsync("Workspace");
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
            finally
            {
                if (existed) PlayerPrefs.SetString(key, original);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator ResumeStepAndTimerAfterReload()
        {
            const string key = "Orbit.Routines.v2";
            bool existed = PlayerPrefs.HasKey(key);
            string original = PlayerPrefs.GetString(key);
            PlayerPrefs.SetString(key, "");
            VisualElement Panel(string name) => GameObject.Find("Orbit Workspace").transform
                .Find(name).GetComponent<UIDocument>().rootVisualElement;
            try
            {
                yield return SceneManager.LoadSceneAsync("Workspace");
                yield return null;
                yield return null;
                var center = Panel("Orbit");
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
                yield return SceneManager.LoadSceneAsync("Workspace");
                yield return null;
                yield return null;
                center = Panel("Orbit");
                Press(center.Q<Button>("library"));
                yield return null;
                Assert.IsTrue(center.Q<Button>("routine-1").ClassListContains("selected"));
                Press(center.Q<Button>("routine-0"));
                yield return null;
                Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"));
                Assert.That(Panel("Timer A").Q<Button>("toggle").Q<Label>().text,
                    Is.Not.EqualTo(Panel("Timer B").Q<Button>("toggle").Q<Label>().text));
                foreach (var name in new[] { "Timer A", "Orbit", "Timer B" })
                {
                    var frame = Panel(name).Q(className: "frame");
                    foreach (var button in frame.Query<Button>().ToList())
                    {
                        Assert.IsTrue(frame.contentRect.Contains(button.ChangeCoordinatesTo(frame,
                            new Vector2(button.layout.width - 1, button.layout.height - 1))), name + " " + button.text);
                    }
                }
            }
            finally
            {
                if (existed) PlayerPrefs.SetString(key, original);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator RayCanReachEachPrimaryButton()
        {
            yield return SceneManager.LoadSceneAsync("Workspace");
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
            yield return SceneManager.LoadSceneAsync("Workspace");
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
                worldPanels++;
                var root = document.rootVisualElement;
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
