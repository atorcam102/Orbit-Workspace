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
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1920, 1080, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                System.IO.Directory.CreateDirectory("Logs");
                System.IO.File.WriteAllBytes($"Logs/Orbit-Desktop-{language}.png", image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
            }
        }

        [UnityTest]
        public IEnumerator ResumeStepAndTimerAfterReload()
        {
            const string key = "Orbit.Routines.v1";
            bool existed = PlayerPrefs.HasKey(key);
            string original = PlayerPrefs.GetString(key);
            PlayerPrefs.DeleteKey(key);
            VisualElement Panel(string name) => GameObject.Find("Orbit Workspace").transform
                .Find(name).GetComponent<UIDocument>().rootVisualElement;
            try
            {
                yield return SceneManager.LoadSceneAsync("Workspace");
                yield return null;
                yield return null;
                var center = Panel("Orbit");
                Press(center.Q<Button>("advance"));
                Press(Panel("Timer A").Q<Button>("toggle"));
                yield return null;
                yield return null;
                var language = center.Q<Button>(className: "language");
                CaptureWorkspace(language.text == "EN" ? "ES" : "EN");
                Press(language);
                yield return null;
                yield return null;
                CaptureWorkspace(language.text == "EN" ? "ES" : "EN");
                Press(language);
                yield return null;
                Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"));
                Press(center.Q<Button>("routine-1"));
                yield return null;
                Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("1 / 5"));
                yield return SceneManager.LoadSceneAsync("Workspace");
                yield return null;
                yield return null;
                center = Panel("Orbit");
                Assert.IsTrue(center.Q<Button>("routine-1").ClassListContains("selected"));
                Press(center.Q<Button>("routine-0"));
                yield return null;
                Assert.That(center.Q<Label>(className: "eyebrow").text, Does.Contain("2 / 5"));
                Assert.That(Panel("Timer A").Q<Button>("toggle").text,
                    Is.Not.EqualTo(Panel("Timer B").Q<Button>("toggle").text));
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
