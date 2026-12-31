using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orbit.Tests
{
    public partial class WorkspaceSmokeTests
    {
        private static IEnumerator OpenBoard()
        {
            yield return SceneManager.LoadSceneAsync("Workspace");
            yield return null;
            yield return null;
            yield return null;
        }

        private static IEnumerator OpenRoutines()
        {
            yield return OpenBoard();
            yield return Tap("open-routines", "Launcher");
        }

        private static IEnumerator Write(string value, string action = "save-text")
        {
            var field = PanelRoot("Launcher").Q<TextField>("board-input");
            Assert.IsNotNull(field);
            field.value = value;
            yield return Tap(action, "Launcher");
        }

        [UnityTest]
        public IEnumerator CreateAndReloadThreeEverydayPanels()
        {
            yield return OpenBoard();
            var menu = PanelRoot("Launcher");
            if (menu.Q<Button>("board-language").Q<Label>().text == "ES")
            {
                CaptureWorkspace("StartEN");
                yield return Tap("board-language", "Launcher");
            }
            CaptureWorkspace("StartES");
            yield return Tap("new-list", "Launcher");
            CaptureWorkspace("Compose");
            Assert.IsFalse(menu.Q<Button>("save-text").enabledInHierarchy);
            yield return Write("Pan de masa madre", "another-item");
            yield return Write("Tomates", "another-item");
            yield return Write("Aceite de oliva", "another-item");
            yield return Write("Café");
            yield return Tap("item-1", "Panel 1");
            yield return Tap("actions", "Panel 1");
            CaptureWorkspace("Manage");
            yield return Tap("change-text", "Launcher");
            yield return Write("La compra");
            yield return Tap("create", "Panel 1");
            yield return Tap("new-note", "Launcher");
            yield return Tap("board-keys", "Launcher");
            yield return Tap("key-h", "Launcher");
            yield return Tap("key-i", "Launcher");
            yield return Tap("symbols", "Launcher");
            yield return Tap("key-!", "Launcher");
            CaptureWorkspace("BoardKeys");
            yield return Tap("save-text", "Launcher");
            Assert.AreEqual("Hi!", PanelRoot("Panel 0").Q<Label>("note-text").text);
            yield return Tap("edit-note", "Panel 0");
            yield return Write("Acuérdate de llevar las llaves.");
            yield return Tap("create", "Panel 0");
            yield return Tap("new-timer", "Launcher");
            yield return Tap("duration-10", "Panel 2");
            yield return Tap("actions", "Panel 2");
            yield return Tap("change-text", "Launcher");
            yield return Write("Horno");
            yield return Tap("toggle", "Panel 2");
            CaptureWorkspace("BoardES");
            yield return Tap("create", "Panel 2");
            CaptureWorkspace("Full");
            yield return Tap("board-settings", "Launcher");
            CaptureWorkspace("BoardSettings");
            yield return Tap("go-back", "Launcher");
            yield return Tap("open-routines", "Launcher");
            yield return Tap("return-board");
            Assert.That(PanelRoot("Panel 1").Q<Button>("item-1").ClassListContains("checked"));
            yield return OpenBoard();
            Assert.AreEqual("Acuérdate de llevar las llaves.", PanelRoot("Panel 0").Q<Label>("note-text").text);
            Assert.AreEqual("La compra", PanelRoot("Panel 1").Q<Label>(className: "panel-title").text);
            Assert.That(PanelRoot("Panel 1").Q<Button>("item-1").ClassListContains("checked"));
            Assert.AreEqual("Pausa", PanelRoot("Panel 2").Q<Button>("toggle").Q<Label>().text);
            yield return Tap("toggle", "Panel 2");
            yield return Tap("actions", "Panel 2");
            yield return Tap("put-away", "Launcher");
            yield return Tap("create", "Panel 1");
            yield return Tap("stored", "Launcher");
            CaptureWorkspace("Stored");
            yield return Tap("restore-0", "Launcher");
            Assert.AreEqual("Seguir", PanelRoot("Panel 2").Q<Button>("toggle").Q<Label>().text);
        }

        [UnityTest]
        public IEnumerator QuickPlacementsSurviveGatherAndNeverOverwriteRoutines()
        {
            const string quick = "Orbit.BoardPlace.v1.desktop.1", daily = "Orbit.Place.v1.desktop.1";
            var start = new Vector3(.35f, 1.65f, 2.2f);
            yield return OpenBoard();
            yield return Tap("new-note", "Launcher");
            yield return Write("Regar las plantas");
            PlayerPrefs.SetString("Orbit.Quick.v1.0", JsonUtility.ToJson(start));
            yield return OpenBoard();
            var center = GameObject.Find("Orbit Workspace").transform.Find("Panel 1");
            Assert.AreEqual(start, center.localPosition);
            yield return Tap("placement", "Panel 1");
            yield return Tap("resize", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            yield return Tap("actions", "Panel 1");
            Assert.IsNull(PanelRoot("Launcher").Q<Button>("put-away"));
            yield return Tap("show-place", "Launcher");
            yield return Tap("place-close", "Panel 1");
            yield return Tap("gather", "Desktop controls");
            Assert.AreNotEqual(start, center.localPosition);
            yield return Tap("placement", "Panel 1");
            yield return Tap("place-return", "Panel 1");
            Assert.AreEqual(start, center.localPosition);
            yield return Tap("create", "Panel 1");
            yield return Tap("open-routines", "Launcher");
            Assert.IsFalse(PlayerPrefs.HasKey(daily));
            yield return Tap("placement");
            yield return Tap("pin-here");
            string routinePin = PlayerPrefs.GetString(daily);
            yield return Tap("return-board");
            Assert.IsNotEmpty(routinePin);
            Assert.AreNotEqual(PlayerPrefs.GetString(quick), routinePin);
            yield return OpenBoard();
            center = GameObject.Find("Orbit Workspace").transform.Find("Panel 1");
            Assert.AreEqual(start, center.localPosition);
            Assert.AreEqual("small", PlayerPrefs.GetString(quick + ".size"));
            yield return Tap("placement", "Panel 1");
            yield return Tap("unpin", "Panel 1");
            yield return Tap("actions", "Panel 1");
            yield return Tap("put-away", "Launcher");
            Assert.IsFalse(PlayerPrefs.HasKey(quick) || PlayerPrefs.HasKey(quick + ".size"));
            yield return Tap("new-timer", "Launcher");
            Assert.AreNotEqual(start, center.localPosition);
            Assert.AreEqual(routinePin, PlayerPrefs.GetString(daily));
        }

        [UnityTest]
        public IEnumerator EditLongListsReuseSlotsAndConfirmDeletes()
        {
            yield return OpenBoard();
            yield return Tap("new-list", "Launcher");
            for (int i = 0; i < 6; i++)
                yield return Write("Paso " + i, i == 5 ? "save-text" : "another-item");
            var list = PanelRoot("Panel 1");
            Assert.IsNull(list.Q<Button>("item-0"));
            yield return Tap("item-5", "Panel 1");
            yield return Tap("edit-item-5", "Panel 1");
            yield return Write("Tarjeta de transporte");
            Assert.IsTrue(list.Q<Button>("item-5").ClassListContains("checked"));
            CaptureWorkspace("SecondPage");
            yield return Tap("edit-item-5", "Panel 1");
            yield return Tap("delete-item", "Launcher");
            yield return Tap("cancel", "Launcher");
            yield return Tap("go-back", "Launcher");
            Assert.IsNotNull(list.Q<Button>("item-5"));
            for (int i = 5; i >= 4; i--)
            {
                yield return Tap("edit-item-" + i, "Panel 1");
                yield return Tap("delete-item", "Launcher");
                yield return Tap("remove-row", "Launcher");
            }
            Assert.IsNotNull(list.Q<Button>("item-0"));
            Assert.IsNull(list.Q<Button>("next-page"));
            yield return Tap("create", "Panel 1");
            yield return Tap("new-note", "Launcher");
            yield return Write(new string('W', 140));
            yield return Tap("create", "Panel 1");
            yield return Tap("new-note", "Launcher");
            yield return Write("Nota 2");
            CaptureWorkspace("LongNote");
            yield return Tap("actions", "Panel 2");
            yield return Tap("delete-panel", "Launcher");
            yield return Tap("cancel", "Launcher");
            yield return Tap("delete-panel", "Launcher");
            yield return Tap("confirm-delete", "Launcher");
            yield return OpenBoard();
            Assert.IsFalse(PanelRoot("Panel 2").Q(className: "frame").visible);
            Assert.AreEqual(140, PanelRoot("Panel 0").Q<Label>("note-text").text.Length);
        }
    }
}
