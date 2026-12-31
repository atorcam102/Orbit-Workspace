using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orbit.Tests
{
    public class WorkspaceSmokeTests
    {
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
                Assert.That(root.Q<TextField>(), Is.Not.Null, document.name);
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
