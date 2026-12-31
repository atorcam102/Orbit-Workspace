using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orbit.Tests
{
    public partial class WorkspaceSmokeTests
    {
        [UnityTest]
        public IEnumerator NearbyNotesReactToTheViewerAndReleaseTheirReminderWithThePin()
        {
            yield return OpenBoard();
            yield return Tap("new-note", "Launcher");
            yield return Write("Take the keys");
            yield return Tap("actions", "Panel 1");
            CheckHandRay(3, "change-text", "proximity", "delete-panel");
            yield return Tap("proximity", "Launcher");
            yield return Tap("radius-1", "Launcher");
            CheckHandRay(3, "radius-0", "radius-3", "walk-preview", "save-radius");
            CaptureWorkspace("Nearby");
            yield return Tap("save-radius", "Launcher");
            yield return null;
            var panel = PanelRoot("Panel 1");
            CheckHandRay(1, "expand");
            CaptureWorkspace("Folded");
            string key = "Orbit.BoardPlace.v1.desktop.1";
            string saved = PlayerPrefs.GetString(key);
            StringAssert.Contains("\"radiusCm\":100", saved);
            yield return Tap("expand", "Panel 1");
            CheckHandRay(1, "edit-note");
            yield return OpenBoard();
            CheckHandRay(1, "expand");
            var camera = Camera.main.transform;
            var start = camera.localPosition;
            camera.localPosition += Vector3.forward * 1.28f;
            yield return new WaitForSecondsRealtime(.55f);
            yield return null;
            Assert.IsNull(PanelRoot("Panel 1").Q<Button>("expand"));
            var alert = PanelRoot("Nearby reminder").Q<Label>("cue-text");
            StringAssert.Contains("Take the keys", alert.text);
            Assert.AreEqual(DisplayStyle.Flex, alert.parent.resolvedStyle.display);
            Assert.AreEqual(saved, PlayerPrefs.GetString(key));
            camera.localPosition = start;
            yield return new WaitForSecondsRealtime(.8f);
            yield return null;
            CheckHandRay(1, "expand");
            yield return Tap("expand", "Panel 1");
            yield return Tap("placement", "Panel 1");
            yield return Tap("unpin", "Panel 1");
            Assert.IsFalse(PlayerPrefs.HasKey(key));
            yield return OpenBoard();
            CheckHandRay(1, "edit-note");
        }

        [UnityTest]
        public IEnumerator APreviewNeverCreatesARealReminderOrChangesPlacement()
        {
            yield return OpenBoard();
            yield return Tap("new-timer", "Launcher");
            var panel = GameObject.Find("Panel 1").transform;
            var initial = panel.localPosition;
            yield return Tap("actions", "Panel 1");
            yield return Tap("proximity", "Launcher");
            yield return Tap("radius-2", "Launcher");
            yield return Tap("walk-preview", "Launcher");
            yield return null;
            CheckHandRay(1, "expand");
            yield return Tap("expand", "Panel 1");
            Assert.AreEqual(initial, panel.localPosition);
            Assert.IsFalse(PlayerPrefs.HasKey("Orbit.BoardPlace.v1.desktop.1"));
            CheckHandRay(1, "toggle");
        }
    }
}
