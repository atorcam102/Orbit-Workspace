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
        public IEnumerator ASecondLocalCopyRestoresLatestEditsAndNeverResurrectsDeletions()
        {
            const string board = "Orbit.Board.v1";
            yield return OpenBoard();
            yield return Tap("board-language", "Launcher");
            string language = PlayerPrefs.GetString(SaveKey);
            Assert.IsNotEmpty(language);
            yield return Tap("new-note", "Launcher");
            yield return Write("Old text");
            yield return Tap("edit-note", "Panel 1");
            yield return Write("Latest text");
            string latest = PlayerPrefs.GetString(board);
            Assert.AreEqual(latest, PlayerPrefs.GetString(board + ".mirror"));
            PlayerPrefs.SetString(board, "{bad");
            PlayerPrefs.DeleteKey(SaveKey);
            yield return OpenBoard();
            Assert.AreEqual(language, PlayerPrefs.GetString(SaveKey));
            Assert.AreEqual(latest, PlayerPrefs.GetString(board));
            StringAssert.Contains("Latest text", latest);
            StringAssert.DoesNotContain("Old text", latest);
            yield return Tap("actions", "Panel 1");
            yield return Tap("delete-panel", "Launcher");
            yield return Tap("confirm-delete", "Launcher");
            StringAssert.DoesNotContain("Latest text", PlayerPrefs.GetString(board + ".mirror"));
            PlayerPrefs.SetString(board, "{bad");
            yield return OpenBoard();
            Assert.IsNotNull(PanelRoot("Launcher").Q<Button>("new-note"));
            StringAssert.DoesNotContain("Latest text", PlayerPrefs.GetString(board));
        }

        [UnityTest]
        public IEnumerator CorruptBoardCannotLendAnOrphanedPinToANewNote()
        {
            const string key = "Orbit.Board.v1";
            const string place = "Orbit.BoardPlace.v1.desktop.1";
            yield return OpenBoard();
            yield return Tap("new-note", "Launcher");
            yield return Write("Old card");
            yield return Tap("placement", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            var record = PlayerPrefs.GetString(place);
            Assert.IsNotEmpty(record);
            PlayerPrefs.SetString(key, "corrupt");
            PlayerPrefs.SetString(key + ".mirror", "{bad");
            yield return OpenBoard();
            Assert.AreEqual("corrupt", PlayerPrefs.GetString(key + ".unreadable"));
            yield return Tap("new-note", "Launcher");
            yield return Write("New card");
            Assert.IsFalse(PlayerPrefs.HasKey(place));
            Assert.AreEqual(record, PlayerPrefs.GetString(place + ".unreadable"));
            yield return Tap("actions", "Panel 1");
            Assert.IsNotNull(PanelRoot("Launcher").Q<Button>("put-away"));
        }

        [UnityTest]
        public IEnumerator InterruptedNoteIsEditableAndLeavingDeliberatelyDiscardsIt()
        {
            const string draft = "Orbit.BoardDraft.v1";
            yield return OpenBoard();
            yield return Tap("new-note", "Launcher");
            PanelRoot("Launcher").Q<TextField>("board-input").value = "Comprar arroz";
            yield return OpenBoard();
            var menu = PanelRoot("Launcher");
            Assert.AreEqual("Comprar arroz", menu.Q<TextField>("board-input").value);
            Assert.IsFalse(PlayerPrefs.HasKey("Orbit.Board.v1"), "A draft is not a committed note");
            yield return Write("Comprar arroz y té");
            Assert.IsFalse(PlayerPrefs.HasKey(draft));
            yield return Tap("edit-note", "Panel 1");
            PanelRoot("Launcher").Q<TextField>("board-input").value = "Descartar";
            yield return Tap("go-back", "Launcher");
            Assert.IsFalse(PlayerPrefs.HasKey(draft));
            yield return OpenBoard();
            yield return Tap("edit-note", "Panel 1");
            Assert.AreEqual("Comprar arroz y té", PanelRoot("Launcher").Q<TextField>("board-input").value);
        }

        [UnityTest]
        public IEnumerator InterruptedListItemResumesOnceAndCannotCrossBoardRevisions()
        {
            const string draft = "Orbit.BoardDraft.v1";
            yield return OpenBoard();
            yield return Tap("new-list", "Launcher");
            yield return Write("Gafas", "another-item");
            var editor = PanelRoot("Launcher");
            editor.Q<TextField>("board-input").value = "Agua";
            var stale = PlayerPrefs.GetString(draft);
            Assert.IsNotEmpty(stale);
            yield return OpenBoard();
            Assert.AreEqual("Agua", PanelRoot("Launcher").Q<TextField>("board-input").value);
            yield return Write("Agua");
            Assert.IsFalse(PlayerPrefs.HasKey(draft));
            yield return Tap("edit-item-1", "Panel 1");
            PanelRoot("Launcher").Q<TextField>("board-input").value = "Una botella";
            yield return OpenBoard();
            Assert.AreEqual("Una botella", PanelRoot("Launcher").Q<TextField>("board-input").value);
            yield return Tap("save-text", "Launcher");
            PlayerPrefs.SetString(draft, stale);
            yield return OpenBoard();
            Assert.IsFalse(PlayerPrefs.HasKey(draft));
            Assert.IsNotNull(PanelRoot("Panel 1").Q<Button>("item-1"));
            Assert.IsNull(PanelRoot("Panel 1").Q<Button>("item-2"));
            StringAssert.Contains("Una botella", PlayerPrefs.GetString("Orbit.Board.v1"));
        }

        [UnityTest]
        public IEnumerator NewCardsLeaveTheMovedShoppingListVisibleAcrossReloads()
        {
            yield return OpenBoard();
            yield return Tap("new-list", "Launcher");
            yield return Tap("list-templates", "Launcher");
            yield return Tap("template-groceries", "Launcher");
            var moved = new Vector3(-1.005f, 1.5f, 2.08f);
            // Old Vector3-only layouts must still load.
            PlayerPrefs.SetString("Orbit.Quick.v1.0", JsonUtility.ToJson(moved));
            yield return OpenBoard();
            yield return Tap("placement", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            const string key = "Orbit.BoardPlace.v1.desktop.1";
            string saved = PlayerPrefs.GetString(key);
            Assert.IsNotEmpty(saved);
            yield return Tap("create", "Panel 1");
            yield return Tap("new-note", "Launcher");
            yield return Write("Té");
            yield return Tap("create", "Panel 0");
            yield return Tap("new-timer", "Launcher");

            var poses = new Pose[3];
            for (int pass = 0; pass < 2; pass++)
            {
                var app = GameObject.Find("Orbit Workspace").transform;
                Assert.AreEqual(moved, app.Find("Panel 1").localPosition);
                Assert.AreEqual(saved, PlayerPrefs.GetString(key));
                for (int i = 0; i < 3; i++)
                {
                    var panel = app.Find("Panel " + i);
                    if (pass == 0) poses[i] = new Pose(panel.localPosition, panel.localRotation);
                    else
                    {
                        Assert.Less(Vector3.Distance(poses[i].position, panel.localPosition), .001f);
                        Assert.Less(Quaternion.Angle(poses[i].rotation, panel.localRotation), .1f);
                    }
                }
                CheckHandRay(1, "item-0", "item-3", "placement", "create");
                CheckHandRay(0, "edit-note", "actions", "placement", "create");
                CheckHandRay(2, "toggle", "plus", "actions", "placement");
                if (pass == 0) yield return OpenBoard();
            }
            CaptureWorkspace("OpenSpace");
        }

        [UnityTest]
        public IEnumerator ReopeningANoteInANarrowGapPreservesBothPinsAndAllControls()
        {
            yield return OpenBoard();
            yield return Tap("new-list", "Launcher");
            yield return Tap("list-templates", "Launcher");
            yield return Tap("template-groceries", "Launcher");
            yield return Tap("create", "Panel 1");
            yield return Tap("new-timer", "Launcher");
            yield return Tap("create", "Panel 0");
            yield return Tap("new-note", "Launcher");
            yield return Write("Té");
            yield return Tap("actions", "Panel 2");
            yield return Tap("put-away", "Launcher");
            // Reproduce two off-centre panels as seen from the emulator after turning.
            var timer = new Vector3(-.63f, 1.5f, 2.16f);
            var list = new Vector3(.53f, 1.18f, 1.89f);
            PlayerPrefs.SetString("Orbit.Quick.v1.-1", JsonUtility.ToJson(timer));
            PlayerPrefs.SetString("Orbit.Quick.v1.0", JsonUtility.ToJson(list));
            yield return OpenBoard();
            foreach (var panel in new[] {"Panel 0", "Panel 1"})
            {
                yield return Tap("placement", panel);
                yield return Tap("pin-here", panel);
            }
            yield return Tap("create", "Panel 1");
            yield return Tap("stored", "Launcher");
            yield return Tap("restore-0", "Launcher");
            Rect Bounds(Transform panel)
            {
                var half = panel.GetComponent<UIDocument>().worldSpaceSize / 200;
                var min = Vector2.positiveInfinity;
                var max = Vector2.negativeInfinity;
                for (int i = 0; i < 4; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? half.x : -half.x, (i & 2) == 0 ? half.y : -half.y, 0);
                    Vector2 point = Camera.main.WorldToViewportPoint(panel.TransformPoint(corner));
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            for (int pass = 0; pass < 2; ++pass)
            {
                if (pass == 1) yield return OpenBoard();
                var app = GameObject.Find("Orbit Workspace").transform;
                Assert.AreEqual(timer, app.Find("Panel 0").localPosition);
                Assert.AreEqual(list, app.Find("Panel 1").localPosition);
                var note = Bounds(app.Find("Panel 2"));
                Assert.IsFalse(note.Overlaps(Bounds(app.Find("Panel 0"))), "Note covers timer");
                Assert.IsFalse(note.Overlaps(Bounds(app.Find("Panel 1"))), "Note covers list");
                Assert.IsTrue(note.xMin > 0 && note.xMax < 1 && note.yMin > 0 && note.yMax < 1);
                Assert.AreEqual("Té", PanelRoot("Panel 2").Q<Label>("note-text").text);
                CheckHandRay(2, "edit-note", "placement", "create");
                CheckHandRay(1, "item-0", "edit-item-3", "placement", "create");
                CheckHandRay(0, "toggle", "plus", "placement");
            }
            CaptureWorkspace("NarrowGap");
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

        [UnityTest]
        public IEnumerator ExchangeSavedPanelsWithoutInterruptingClocksOrMovingPins()
        {
            yield return OpenBoard();
            yield return Tap("new-list", "Launcher");
            yield return Write("Leche", "another-item");
            yield return Write("Café");
            yield return Tap("item-1", "Panel 1");
            yield return Tap("actions", "Panel 1");
            yield return Tap("put-away", "Launcher");
            yield return Tap("new-note", "Launcher");
            yield return Write("Pasar por la farmacia");
            yield return Tap("placement", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            string originalPin = PlayerPrefs.GetString("Orbit.BoardPlace.v1.desktop.1");
            yield return Tap("create", "Panel 1");
            yield return Tap("new-timer", "Launcher");
            yield return Tap("toggle", "Panel 0");
            yield return Tap("create", "Panel 0");
            yield return Tap("new-note", "Launcher");
            yield return Write("Sacar la ropa");
            yield return Tap("create", "Panel 2");
            yield return Tap("stored", "Launcher");
            yield return Tap("restore-0", "Launcher");
            var menu = PanelRoot("Launcher");
            Assert.IsFalse(menu.Q<Button>("swap-0").enabledInHierarchy);
            Assert.IsFalse(menu.Q<Button>("swap-1").enabledInHierarchy);
            CheckHandRay(3, "swap-2", "go-back");
            CaptureWorkspace("Swap");
            yield return Tap("go-back", "Launcher");
            yield return Tap("restore-0", "Launcher");
            yield return Tap("swap-2", "Launcher");
            yield return OpenBoard();
            Assert.AreEqual(originalPin, PlayerPrefs.GetString("Orbit.BoardPlace.v1.desktop.1"));
            Assert.IsTrue(PanelRoot("Panel 0").Q<Button>("reset").enabledInHierarchy);
            Assert.IsTrue(PanelRoot("Panel 2").Q<Button>("item-1").ClassListContains("checked"));
            yield return Tap("create", "Panel 2");
            yield return Tap("stored", "Launcher");
            Assert.AreEqual("Sacar la ropa", PanelRoot("Launcher").Q<Button>("restore-0").Q<Label>().text);
        }

        [UnityTest]
        public IEnumerator ListsStartWithoutTypingAndRepeatWithTheirEditsAndPinIntact()
        {
            yield return OpenBoard();
            yield return Tap("new-list", "Launcher");
            CheckHandRay(3, "list-templates");
            yield return Tap("board-keys", "Launcher");
            CheckHandRay(3, "list-templates", "key-a");
            yield return Tap("list-templates", "Launcher");
            CheckHandRay(3, "template-groceries", "template-leaving", "template-trip");
            CaptureWorkspace("Templates");
            yield return Tap("go-back", "Launcher");
            yield return Tap("list-templates", "Launcher");
            yield return Tap("template-leaving", "Launcher");
            yield return Tap("edit-item-2", "Panel 1");
            yield return Write("Billete de tren");
            yield return Tap("placement", "Panel 1");
            yield return Tap("pin-here", "Panel 1");
            var pin = PlayerPrefs.GetString("Orbit.BoardPlace.v1.desktop.1");
            for (int i = 0; i < 4; i++) yield return Tap("item-" + i, "Panel 1");
            CheckHandRay(1, "reuse-list", "add-item");
            CaptureWorkspace("ListDone");
            yield return Tap("reuse-list", "Panel 1");
            yield return Tap("cancel", "Launcher");
            Assert.IsTrue(PanelRoot("Panel 1").Q<Button>("item-2").ClassListContains("checked"));
            yield return Tap("actions", "Panel 1");
            yield return Tap("reuse-list", "Launcher");
            yield return Tap("confirm-reuse", "Launcher");
            yield return OpenBoard();
            for (int i = 0; i < 4; i++)
                Assert.IsFalse(PanelRoot("Panel 1").Q<Button>("item-" + i).ClassListContains("checked"));
            Assert.AreEqual("Billete de tren", PanelRoot("Panel 1").Q<Button>("item-2").Q<Label>().text);
            Assert.AreEqual(pin, PlayerPrefs.GetString("Orbit.BoardPlace.v1.desktop.1"));
        }

        [UnityTest]
        public IEnumerator ExactTimerRejectsInvalidSecondsAndKeepsTimeOnReload()
        {
            yield return OpenBoard();
            yield return Tap("new-timer", "Launcher");
            CheckHandRay(1, "set-duration");
            yield return Tap("set-duration", "Panel 1");
            var menu = PanelRoot("Launcher");
            yield return Tap("clear-time", "Launcher");
            Assert.IsFalse(menu.Q<Button>("duration-play").enabledInHierarchy);
            yield return Tap("num-6", "Launcher");
            yield return Tap("num-0", "Launcher");
            Assert.IsFalse(menu.Q<Button>("duration-save").enabledInHierarchy);
            yield return Tap("clear-time", "Launcher");
            yield return Tap("num-2", "Launcher");
            yield return Tap("num-3", "Launcher");
            yield return Tap("num-1", "Launcher");
            yield return Tap("erase-time", "Launcher");
            yield return Tap("num-0", "Launcher");
            Assert.AreEqual("02:30", menu.Q<Label>(className: "duration-value").text);
            CheckHandRay(3, "duration-play", "num-1", "num-9", "num-0", "erase-time", "clear-time");
            CaptureWorkspace("Duration");
            yield return Tap("duration-save", "Launcher");
            yield return Tap("minus", "Panel 1");
            yield return Tap("minus", "Panel 1");
            yield return OpenBoard();
            var center = PanelRoot("Panel 1");
            Assert.AreEqual("00:30", center.Q<Label>(className: "digits").text);
            Assert.IsFalse(center.Q<Button>("minus").enabledInHierarchy);
            yield return Tap("set-duration", "Panel 1");
            yield return Tap("duration-play", "Launcher");
            yield return Tap("toggle", "Panel 1");
            yield return OpenBoard();
            center = PanelRoot("Panel 1");
            Assert.AreEqual(DisplayStyle.None, center.Q<Button>("set-duration").resolvedStyle.display);
            yield return Tap("reset", "Panel 1");
            Assert.AreEqual("00:30", center.Q<Label>(className: "digits").text);
            yield return Tap("plus", "Panel 1");
            Assert.AreEqual("01:30", center.Q<Label>(className: "digits").text);
        }

        [UnityTest]
        public IEnumerator AQuietTimerAlertsWithoutTakingOverAnOpenDraft()
        {
            yield return OpenBoard();
            yield return Tap("board-settings", "Launcher");
            yield return Tap("sound", "Launcher");
            yield return Tap("go-back", "Launcher");
            yield return Tap("new-timer", "Launcher");
            yield return Tap("actions", "Panel 1");
            yield return Tap("change-text", "Launcher");
            yield return Write("Té");
            yield return Tap("set-duration", "Panel 1");
            yield return Tap("num-2", "Launcher");
            yield return Tap("duration-play", "Launcher");
            yield return Tap("create", "Panel 1");
            yield return Tap("new-note", "Launcher");
            var field = PanelRoot("Launcher").Q<TextField>("board-input");
            field.value = "Acabar la lista";
            yield return new WaitForSecondsRealtime(2.15f);
            yield return null;
            var message = PanelRoot("Timer notice").Q<Label>("timer-message");
            StringAssert.Contains("Té", message.text);
            Assert.AreEqual(DisplayStyle.Flex, message.parent.resolvedStyle.display);
            Assert.Greater(message.parent.resolvedStyle.width, 90);
            var position = Camera.main.transform.InverseTransformPoint(
                GameObject.Find("Orbit Workspace").transform.Find("Timer notice").position);
            Assert.That(position.z, Is.GreaterThan(0));
            Assert.That(position.y / position.z, Is.InRange(.31f, .40f),
                "Keep a quiet alert between the composer and the top of the narrowest field of view.");
            Assert.AreEqual(LayerMask.NameToLayer("Ignore Raycast"),
                GameObject.Find("Orbit Workspace").transform.Find("Timer notice").gameObject.layer);
            Assert.AreEqual("Acabar la lista", field.value);
            CheckHandRay(3, "save-text");
            CaptureWorkspace("QuietAlert");
            yield return Tap("save-text", "Launcher");
            Assert.AreEqual("Acabar la lista", PanelRoot("Panel 0").Q<Label>("note-text").text);
            Assert.AreEqual("00:00", PanelRoot("Panel 1").Q<Label>(className: "digits").text);
            yield return Tap("toggle", "Panel 1");
            Assert.AreEqual("00:02", PanelRoot("Panel 1").Q<Label>(className: "digits").text);
        }

        private static object TargetPanel(int index)
        {
            var component = GameObject.Find("Orbit Workspace").GetComponent("Workspace");
            var targets = (System.Array)component.GetType().GetField("panels",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(component);
            return targets.GetValue(index);
        }

        private static void CheckHandRay(int index, params string[] controls)
        {
            var panel = TargetPanel(index);
            var type = panel.GetType();
            var surface = (Transform)type.GetProperty("Surface").GetValue(panel);
            var root = surface.GetComponent<UIDocument>().rootVisualElement;
            var frame = root.Q(className: "frame");
            var eye = Camera.main.transform.position;
            Physics.SyncTransforms();
            foreach (var id in controls)
            {
                var button = root.Q<Button>(id);
                Assert.IsNotNull(button, id);
                Assert.IsTrue(button.visible && button.enabledInHierarchy, id);
                var center = button.ChangeCoordinatesTo(frame, button.contentRect.center) - frame.contentRect.center;
                var point = surface.TransformPoint(new Vector3(center.x, -center.y, 0) / 100);
                Assert.IsTrue(Physics.Raycast(eye, point - eye, out var hit, 6,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), id);
                Assert.That(hit.transform, Is.SameAs(surface),
                    $"{hit.transform.name} intercepted {surface.name}/{id}. Target {point}, actual hit {hit.point}, " +
                    $"collider {hit.collider.GetType().Name} enabled {hit.collider.enabled}.");
                Assert.That(type.GetMethod("ButtonAt").Invoke(panel, new object[] {hit.point}), Is.SameAs(button), id);
            }
        }

        [UnityTest]
        public IEnumerator RaysReachCreationTypingAndPlacedPanels()
        {
            yield return OpenBoard();
            CheckHandRay(3, "new-note", "new-list", "new-timer", "open-routines", "board-language", "board-settings");
            yield return Tap("new-note", "Launcher");
            yield return Tap("board-keys", "Launcher");
            CheckHandRay(3, "key-q", "key-p", "key-ñ", "key-z", "caps", "erase", "symbols", "space");
            yield return Tap("key-a", "Launcher");
            CheckHandRay(3, "save-text", "key-y");
            yield return Tap("save-text", "Launcher");
            CheckHandRay(1, "edit-note", "actions", "placement", "create");
            yield return Tap("create", "Panel 1");
            yield return Tap("new-list", "Launcher");
            yield return Write("Leche");
            yield return Tap("create", "Panel 0");
            yield return Tap("new-timer", "Launcher");
            CheckHandRay(0, "edit-item-0", "item-0", "add-item", "placement");
            CheckHandRay(1, "edit-note", "actions", "placement", "create");
            CheckHandRay(2, "minus", "duration-25", "toggle", "plus", "actions");
            yield return Tap("toggle", "Panel 2");
            CheckHandRay(2, "reset", "toggle", "plus");
            yield return Tap("placement", "Panel 2");
            CheckHandRay(2, "pin-here", "link-card", "resize");
            yield return Tap("resize", "Panel 2");
            CheckHandRay(2, "pin-here", "link-card", "place-close");
        }

        [UnityTest]
        public IEnumerator KeepTheWholePanelWithinReachAtEveryDesktopEdge()
        {
            yield return OpenBoard();
            foreach (var text in new[] {"Casa", "Cocina", "Dormitorio"})
            {
                yield return Tap("new-note", "Launcher");
                yield return Write(text);
                if (text != "Dormitorio") yield return Tap("create", "Panel 1");
            }
            var dock = PanelRoot("Desktop controls");
            Assert.AreEqual("Cocina", dock.Q<Button>("show-0").Q<Label>().text);
            Assert.AreEqual("Casa", dock.Q<Button>("show-1").Q<Label>().text);
            Assert.AreEqual("Dormitorio", dock.Q<Button>("show-2").Q<Label>().text);
            var camera = Camera.main;
            try
            {
                foreach (float aspect in new[] {4f / 3, 16f / 9, 21f / 9})
                {
                    camera.aspect = aspect;
                    yield return null;
                    yield return null;
                    for (int i = 0; i < 3; i++)
                    {
                        var panel = TargetPanel(i);
                        var surface = GameObject.Find("Orbit Workspace").transform.Find("Panel " + i);
                        Vector2 half = surface.GetComponent<UIDocument>().worldSpaceSize / 200f;
                        foreach (float x in new[] {-5f, 5f})
                        foreach (float y in new[] {0f, 3f})
                        {
                            panel.GetType().GetMethod("MoveTo").Invoke(panel, new object[] {new Vector3(x, y, 1.38f)});
                            foreach (float sign in new[] {-1f, 1f})
                            {
                                var bottom = camera.WorldToViewportPoint(surface.TransformPoint(sign * half.x, -half.y, 0));
                                var top = camera.WorldToViewportPoint(surface.TransformPoint(sign * half.x, half.y, 0));
                                Assert.That(bottom.x, Is.InRange(.01f, .99f), surface.name);
                                Assert.That(bottom.y, Is.GreaterThan(.12f), surface.name);
                                Assert.That(top.y, Is.LessThan(.99f), surface.name);
                            }
                        }
                    }
                }
            }
            finally { camera.ResetAspect(); }
        }

        [UnityTest]
        public IEnumerator NewSpaceWorksOfflineInEnglishAndPreservesSavedItems()
        {
            yield return OpenBoard();
            var menu = PanelRoot("Launcher");
            if (menu.Q<Button>("board-language").Q<Label>().text == "EN")
                yield return Tap("board-language", "Launcher");
            CaptureWorkspace("StartEN");
            yield return Tap("new-list", "Launcher");
            yield return Write("Sourdough", "another-item");
            yield return Write("Cherry tomatoes", "another-item");
            yield return Write("Olive oil", "another-item");
            yield return Write("Coffee");
            yield return Tap("item-1", "Panel 1");
            yield return Tap("actions", "Panel 1");
            yield return Tap("change-text", "Launcher");
            yield return Write("Groceries");
            yield return Tap("create", "Panel 1");
            yield return Tap("new-note", "Launcher");
            yield return Write("Take the spare keys when you leave.");
            yield return Tap("create", "Panel 0");
            yield return Tap("new-timer", "Launcher");
            yield return Tap("duration-10", "Panel 2");
            yield return Tap("actions", "Panel 2");
            yield return Tap("change-text", "Launcher");
            yield return Write("Oven");
            yield return Tap("toggle", "Panel 2");
            CaptureWorkspace("BoardEN");
            yield return Tap("actions", "Panel 2");
            Assert.IsNull(menu.Q<Button>("put-away"));
            yield return Tap("go-back", "Launcher");
            yield return Tap("toggle", "Panel 2");
            yield return Tap("create", "Panel 1");
            yield return Tap("board-settings", "Launcher");
            yield return Tap("sky-1", "Launcher");
            yield return Tap("go-back", "Launcher");
            yield return Tap("close-home", "Launcher");
            CaptureWorkspace("DayBoard");
            yield return Tap("actions", "Panel 0");
            yield return Tap("put-away", "Launcher");
            yield return OpenBoard();
            yield return Tap("create", "Panel 1");
            yield return Tap("stored", "Launcher");
            yield return Tap("restore-0", "Launcher");
            Assert.AreEqual("Take the spare keys when you leave.", PanelRoot("Panel 0").Q<Label>("note-text").text);
            Assert.AreEqual("Resume", PanelRoot("Panel 2").Q<Button>("toggle").Q<Label>().text);
            Assert.IsTrue(PanelRoot("Panel 1").Q<Button>("item-1").ClassListContains("checked"));
        }
    }
}
