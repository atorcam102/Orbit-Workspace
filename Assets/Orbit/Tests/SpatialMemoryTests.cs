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

        [UnityTest]
        public IEnumerator MarkAnItemFollowTheGuideAndDeleteItWithoutTakingAPanelSlot()
        {
            yield return OpenBoard();
            yield return Tap("new-note", "Launcher");
            yield return Write("Leave this alone");
            yield return Tap("create", "Panel 1");
            CheckHandRay(3, "find", "new-note");
            yield return Tap("find", "Launcher");
            CaptureWorkspace("MarkItem");
            CheckHandRay(3, "mark-wallet", "custom-mark");
            yield return Tap("mark-wallet", "Launcher");
            CheckHandRay(3, "mark-nearer", "mark-further", "save-mark");
            var menu = GameObject.Find("Launcher").transform;
            float z = menu.localPosition.z;
            yield return Tap("mark-nearer", "Launcher");
            Assert.Less(menu.localPosition.z, z);
            CaptureWorkspace("MarkPlace");
            yield return Tap("save-mark", "Launcher");
            yield return null;
            var root = PanelRoot("Launcher");
            CheckHandRay(3, "go-back");
            Assert.IsNotNull(root.Q<Label>("guide-description"));
            var eye = Camera.main.transform;
            var start = eye.localPosition;
            eye.localPosition += Vector3.right * .5f;
            yield return null;
            yield return null;
            CaptureWorkspace("Guide");
            eye.localRotation = Quaternion.Euler(0, 170, 0);
            yield return null;
            yield return null;
            var guidance = root.Q<Label>("guide-description").text;
            Assert.IsTrue(guidance.Contains("Turn") || guidance.Contains("Gira"), guidance);
            eye.localPosition = start;
            eye.localRotation = Quaternion.identity;
            yield return Tap("go-back", "Launcher");
            CheckHandRay(3, "guide-0", "move-mark-0", "forget-mark-0");
            yield return Tap("go-back", "Launcher");
            yield return Tap("close-home", "Launcher");
            Assert.AreEqual("Leave this alone", PanelRoot("Panel 1").Q<Label>("note-text").text);
            yield return OpenBoard();
            yield return Tap("create", "Panel 1");
            yield return Tap("find", "Launcher");
            yield return Tap("move-mark-0", "Launcher");
            yield return Tap("mark-further", "Launcher");
            yield return Tap("save-mark", "Launcher");
            yield return Tap("go-back", "Launcher");
            Assert.IsNull(PanelRoot("Launcher").Q<Button>("guide-1"));
            yield return Tap("forget-mark-0", "Launcher");
            yield return Tap("delete-mark", "Launcher");
            CheckHandRay(3, "custom-mark");
            yield return Tap("custom-mark", "Launcher");
            yield return Write("Bufanda");
            yield return Tap("save-mark", "Launcher");
            yield return Tap("go-back", "Launcher");
            StringAssert.Contains("Bufanda", PlayerPrefs.GetString("Orbit.Places.desktop.v1"));
            Assert.IsFalse(PlayerPrefs.HasKey("Orbit.BoardDraft.v1"));
        }

        [UnityTest]
        public IEnumerator SpacesKeepTheirOwnPinsAndNotifyWhileAway()
        {
            yield return OpenBoard();
            yield return Tap("new-note", "Launcher");
            yield return Write("Never replace this");
            yield return Tap("placement", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            var homePin = PlayerPrefs.GetString("Orbit.BoardPlace.v1.desktop.1");
            yield return Tap("create", "Panel 1");
            CheckHandRay(3, "spaces", "find", "board-settings", "close-home");
            yield return Tap("spaces", "Launcher");
            CaptureWorkspace("Spaces");
            CheckHandRay(3, "open-space-1", "edit-space-3", "create-space");
            yield return Tap("open-space-1", "Launcher");
            CheckHandRay(1, "item-0");
            Assert.IsFalse(PanelRoot("Panel 1").Q<Button>("placement").ClassListContains("placed"));
            yield return Tap("item-1", "Panel 1");
            yield return Tap("placement", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            Assert.IsTrue(PlayerPrefs.HasKey("Orbit.BoardPlace.v1.desktop.1.space1"));
            Assert.AreEqual(homePin, PlayerPrefs.GetString("Orbit.BoardPlace.v1.desktop.1"));
            CaptureWorkspace("Kitchen");
            yield return Tap("set-duration", "Panel 0");
            yield return Tap("num-3", "Launcher");
            yield return Tap("duration-play", "Launcher");
            yield return Tap("create", "Panel 1");
            yield return Tap("spaces", "Launcher");
            yield return Tap("open-space-0", "Launcher");
            Assert.AreEqual("Never replace this", PanelRoot("Panel 1").Q<Label>("note-text").text);
            Assert.IsTrue(PanelRoot("Panel 1").Q<Button>("placement").ClassListContains("placed"));
            yield return new WaitForSecondsRealtime(3.35f);
            var alert = PanelRoot("Timer notice").Q<Label>("timer-message");
            Assert.That(alert.text.Contains("Kitchen") || alert.text.Contains("Cocina"), alert.text);
            yield return Tap("create", "Panel 1");
            yield return Tap("spaces", "Launcher");
            yield return Tap("open-space-1", "Launcher");
            yield return OpenBoard();
            Assert.IsTrue(PanelRoot("Panel 1").Q<Button>("item-1").ClassListContains("checked"));
            Assert.IsTrue(PanelRoot("Panel 1").Q<Button>("placement").ClassListContains("placed"));
            yield return Tap("create", "Panel 1");
            yield return Tap("spaces", "Launcher");
            yield return Tap("create-space", "Launcher");
            yield return Write("Taller");
            yield return Tap("new-note", "Launcher");
            yield return Write("Prueba");
            yield return Tap("create", "Panel 1");
            yield return Tap("spaces", "Launcher");
            yield return Tap("edit-space-4", "Launcher");
            yield return Tap("rename-space", "Launcher");
            yield return Write("Garaje");
            yield return Tap("visit-space", "Launcher");
            yield return OpenBoard();
            Assert.AreEqual("Prueba", PanelRoot("Panel 1").Q<Label>("note-text").text);
            StringAssert.Contains("Garaje", PlayerPrefs.GetString("Orbit.Spaces.desktop.v1"));
        }

        [UnityTest]
        public IEnumerator SpaceSwitchesOnlyOnReturnAndRespectsAnEditor()
        {
            yield return OpenBoard();
            yield return Tap("spaces", "Launcher");
            yield return Tap("edit-space-2", "Launcher");
            yield return Tap("space-link", "Launcher");
            CaptureWorkspace("SpaceLink");
            yield return Tap("go-back", "Launcher");
            yield return Tap("go-back", "Launcher");
            yield return Tap("new-note", "Launcher");
            yield return Write("Home note");
            var eye = Camera.main.transform;
            var start = eye.localPosition;
            yield return new WaitForSecondsRealtime(.42f);
            eye.localPosition += Vector3.right * 2.8f;
            yield return new WaitForSecondsRealtime(.52f);
            yield return Tap("edit-note", "Panel 1");
            eye.localPosition = start;
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.IsNotNull(PanelRoot("Launcher").Q<TextField>("board-input"));
            yield return Write("Still here");
            yield return new WaitForSecondsRealtime(1.55f);
            CheckHandRay(1, "item-0");
            yield return Tap("create", "Panel 1");
            yield return Tap("spaces", "Launcher");
            yield return Tap("open-space-0", "Launcher");
            yield return new WaitForSecondsRealtime(1.25f);
            Assert.AreEqual("Still here", PanelRoot("Panel 1").Q<Label>("note-text").text);
        }
    }
}
