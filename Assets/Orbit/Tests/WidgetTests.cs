using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Orbit.Tests
{
    public partial class WorkspaceSmokeTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static object ActiveBoard()
        {
            var app = GameObject.Find("Orbit Workspace").GetComponent("Workspace");
            return app.GetType().GetField("board", Hidden).GetValue(app);
        }

        private static string CurrentMedia(string extension)
        {
            var board = ActiveBoard();
            var state = board.GetType().GetField("state", Hidden).GetValue(board);
            object card = state.GetType().GetMethod("At").Invoke(state, new object[] {1});
            string id = (string)card.GetType().GetField("media").GetValue(card);
            Assert.IsTrue(System.Guid.TryParseExact(id, "N", out _));
            return Path.Combine(Application.persistentDataPath, "OrbitMedia", id + extension);
        }

        [UnityTest]
        public IEnumerator SyntheticVoiceNoteCanBePreviewedPlacedStoredAndDeletedLocally()
        {
            yield return OpenBoard();
            CheckHandRay(3, "voice");
            yield return Tap("voice", "Launcher");
            CheckHandRay(3, "go-back", "record");
            CaptureWorkspace("VoiceStudio");

            // Supply a synthetic finished take. Never request device permissions or open a microphone.
            var board = ActiveBoard();
            var wave = board.GetType().Assembly.GetType("Orbit.Core.VoiceWave");
            var samples = new float[32000];
            for (int i = 0; i < samples.Length; ++i)
                samples[i] = Mathf.Sin(i * .15f) * (.05f + .04f * Mathf.Cos(i * .0011f));
            var take = wave.GetMethod("Capture").Invoke(null, new object[] {8000, 1, samples});
            board.GetType().GetMethod("VoiceStudio", Hidden).Invoke(board, new[] {take});
            yield return null;
            yield return null;
            CheckHandRay(3, "retry-voice", "play-voice", "save-voice");
            CaptureWorkspace("VoicePreview");
            yield return Tap("save-voice", "Launcher");
            var path = CurrentMedia(".wav");
            try
            {
                Assert.AreEqual(64044, new FileInfo(path).Length);
                CheckHandRay(1, "play-voice");
                yield return Tap("actions", "Panel 1");
                yield return Tap("change-text", "Launcher");
                yield return Write("Car keys");
                yield return Tap("actions", "Panel 1");
                yield return Tap("put-away", "Launcher");
                yield return OpenBoard();
                Assert.IsTrue(File.Exists(path));
                yield return Tap("stored", "Launcher");
                yield return Tap("restore-0", "Launcher");
                CaptureWorkspace("VoicePanel");
                yield return Tap("play-voice", "Panel 1");
                var speaker = GameObject.Find("Panel 1").GetComponent<AudioSource>();
                Assert.IsNotNull(speaker);
                Assert.AreEqual(32000, speaker.clip.samples);
                Assert.Greater(speaker.spatialBlend, 0);
                yield return Tap("actions", "Panel 1");
                yield return null;
                Assert.IsTrue(speaker == null);
                yield return Tap("go-back", "Launcher");

                File.WriteAllBytes(path, new byte[8]);
                yield return OpenBoard();
                CheckHandRay(1, "retry-media", "actions");
                yield return Tap("actions", "Panel 1");
                yield return Tap("delete-panel", "Launcher");
                yield return Tap("confirm-delete", "Launcher");
                Assert.IsFalse(File.Exists(path));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [UnityTest]
        public IEnumerator LocalClockCalendarAndHabitSurviveReload()
        {
            yield return OpenBoard();
            yield return Tap("widgets", "Launcher");
            CheckHandRay(3, "widget-time", "widget-habit", "widget-calendar", "widget-timer");
            CaptureWorkspace("Widgets");
            yield return Tap("widget-habit", "Launcher");
            bool spanish = Application.systemLanguage == SystemLanguage.Spanish;
            yield return Write(spanish ? "Leer 10 min" : "Read 10 min");
            yield return Tap("habit-toggle", "Panel 1");
            var habit = PanelRoot("Panel 1");
            Assert.AreEqual("1", habit.Q<Label>(className: "habit-count").text);
            Assert.AreEqual(1, habit.Query(className: "done").ToList().Count);
            yield return Tap("create", "Panel 1");
            yield return Tap("widgets", "Launcher");
            yield return Tap("widget-calendar", "Launcher");
            int day = System.DateTime.Today.Day;
            string button = "day-" + day;
            CheckHandRay(0, "day-1", "day-28", "earlier", "later", "today", button);
            yield return Tap("later", "Panel 0");
            yield return Tap("day-2", "Panel 0");
            yield return Write("Walk");
            yield return Tap("earlier", "Panel 0");
            yield return Tap(button, "Panel 0");
            string plan = spanish ? "Café con Sam" : "Coffee with Sam";
            yield return Write(plan);
            yield return Tap("create", "Panel 1");
            yield return Tap("widgets", "Launcher");
            yield return Tap("widget-time", "Launcher");
            CheckHandRay(2, "set-alarm", "time-format");
            yield return Tap("time-format", "Panel 2");
            yield return Tap("set-alarm", "Panel 2");
            yield return Tap("num-2", "Launcher");
            yield return Tap("num-4", "Launcher");
            yield return Tap("num-1", "Launcher");
            yield return Tap("num-5", "Launcher");
            Assert.IsFalse(PanelRoot("Launcher").Q<Button>("duration-save").enabledSelf);
            yield return Tap("clear-time", "Launcher");
            yield return Tap("num-7", "Launcher");
            yield return Tap("num-3", "Launcher");
            yield return Tap("num-0", "Launcher");
            CaptureWorkspace("DailyAlarm");
            yield return Tap("duration-save", "Launcher");
            yield return OpenBoard();
            var month = PanelRoot("Panel 0");
            Assert.IsNotNull(month.Q<Button>(button).Q(className: "entry-dot"));
            StringAssert.Contains(plan, month.Q<Button>("today").Q<Label>().text);
            Assert.AreEqual("1", PanelRoot("Panel 1").Q<Label>(className: "habit-count").text);
            var clock = PanelRoot("Panel 2");
            Assert.AreEqual("07:30", clock.Q<Button>("set-alarm").Q<Label>().text);
            Assert.AreEqual("24 h", clock.Q<Button>("time-format").Q<Label>().text);
            CaptureWorkspace("Day");
            yield return Tap("set-alarm", "Panel 2");
            yield return Tap("duration-play", "Launcher");
            Assert.AreNotEqual("07:30", clock.Q<Button>("set-alarm").Q<Label>().text);
            yield return Tap("habit-toggle", "Panel 1");
            Assert.AreEqual("0", PanelRoot("Panel 1").Q<Label>(className: "habit-count").text);
            yield return Tap("later", "Panel 0");
            yield return Tap("day-2", "Panel 0");
            Assert.AreEqual("Walk", PanelRoot("Launcher").Q<TextField>("board-input").value);
            yield return Tap("delete-item", "Launcher");
            Assert.IsNull(month.Q<Button>("day-2").Q(className: "entry-dot"));
        }

        [UnityTest]
        public IEnumerator TimerStylePersistsAndAFullBoardKeepsEveryPanel()
        {
            yield return OpenBoard();
            yield return Tap("spaces", "Launcher");
            yield return Tap("open-space-1", "Launcher");
            yield return Tap("actions", "Panel 0");
            yield return Tap("timer-style", "Launcher");
            CheckHandRay(3, "style-0", "style-1", "style-2", "small", "large", "save-style");
            yield return Tap("style-2", "Launcher");
            yield return Tap("small", "Launcher");
            yield return new WaitForSecondsRealtime(.32f);
            Assert.IsTrue(PanelRoot("Launcher").Q<Button>("style-2").ClassListContains("picked"));
            CaptureWorkspace("TimerStyle");
            yield return Tap("save-style", "Launcher");
            yield return OpenBoard();
            Assert.IsTrue(PlayerPrefs.GetString("Orbit.Board.v1.space1").Contains("\"palette\":2"));
            Assert.IsNotNull(PanelRoot("Panel 0").Q(className: "dial-coral"));
            yield return Tap("create", "Panel 1");
            yield return Tap("widgets", "Launcher");
            yield return Tap("widget-time", "Launcher");
            yield return Tap("swap-2", "Launcher");
            CheckHandRay(2, "time-format");
            yield return Tap("create", "Panel 1");
            CheckHandRay(3, "widgets", "voice", "stored", "open-routines");
            CaptureWorkspace("FullWidgets");
            yield return Tap("stored", "Launcher");
            yield return Tap("restore-0", "Launcher");
            yield return Tap("swap-2", "Launcher");
            CheckHandRay(2, "edit-note");
        }

        [UnityTest]
        public IEnumerator PhotoFrameKeepsOnlyAResizedLocalCopyAndForgetsItOnDelete()
        {
            yield return OpenBoard();
            yield return Tap("widgets", "Launcher");
            CheckHandRay(3, "widget-photo");
            yield return Tap("widget-photo", "Launcher");
            CheckHandRay(3, "choose-photo", "sample-photo");
            yield return Tap("sample-photo", "Launcher");
            CheckHandRay(3, "save-photo");
            Assert.IsNotNull(PanelRoot("Launcher").Q<Image>("preview-photo").image);
            yield return Tap("go-back", "Launcher");
            // Exercise the same post-picker callback with a generated local test image.
            var board = ActiveBoard();
            var finish = board.GetType().GetMethod("FinishPhoto", Hidden);
            var outcome = System.Enum.Parse(finish.GetParameters()[0].ParameterType, "Selected");
            finish.Invoke(board, new object[] {outcome, new byte[17]});
            yield return null;
            Assert.IsNotNull(PanelRoot("Launcher").Q<Button>("choose-photo"));
            var original = new Texture2D(1600, 800, TextureFormat.RGB24, false);
            var pixels = new Color32[1600 * 800];
            for (int i = 0; i < pixels.Length; ++i)
                pixels[i] = new Color32((byte)(i % 1600 / 8), (byte)(i / 1600 / 4), 156, 255);
            original.SetPixels32(pixels);
            original.Apply();
            byte[] jpeg = original.EncodeToJPG();
            Object.Destroy(original);
            finish.Invoke(board, new object[] {outcome, jpeg});
            yield return null;
            yield return null;
            yield return Tap("save-photo", "Launcher");
            var path = CurrentMedia(".img");
            try
            {
                Assert.IsTrue(File.Exists(path));
                CheckHandRay(1, "fit-photo");
                yield return Tap("fit-photo", "Panel 1");
                yield return OpenBoard();
                var frame = PanelRoot("Panel 1").Q<Image>("picture");
                Assert.AreEqual(1280, frame.image.width);
                Assert.AreEqual(640, frame.image.height);
                Assert.AreEqual(ScaleMode.ScaleAndCrop, frame.scaleMode);
                yield return Tap("fit-photo", "Panel 1");
                Assert.AreEqual(ScaleMode.ScaleToFit, frame.scaleMode);
                yield return Tap("actions", "Panel 1");
                yield return Tap("delete-panel", "Launcher");
                yield return Tap("confirm-delete", "Launcher");
                Assert.IsFalse(File.Exists(path));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [UnityTest]
        public IEnumerator AmbientFoldsAndReopensWithoutMovingCardsOrHidingAnAlarm()
        {
            yield return OpenBoard();
            yield return Tap("board-settings", "Launcher");
            CheckHandRay(3, "ambient", "sound");
            yield return Tap("ambient", "Launcher");
            Assert.AreEqual("on", PlayerPrefs.GetString("Orbit.Ambient.v1"));
            CaptureWorkspace("AmbientSettings");
            yield return Tap("go-back", "Launcher");
            yield return Tap("spaces", "Launcher");
            yield return Tap("open-space-1", "Launcher");
            yield return OpenBoard();
            yield return Tap("set-duration", "Panel 0");
            yield return Tap("num-7", "Launcher");
            yield return Tap("duration-play", "Launcher");
            var pose = GameObject.Find("Panel 2").transform;
            var here = pose.position;
            var left = PanelRoot("Panel 0");
            var right = PanelRoot("Panel 2");
            yield return new WaitForSecondsRealtime(4.65f);
            CheckHandRay(0, "expand");
            CheckHandRay(2, "expand");
            CaptureWorkspace("Ambient");
            var panel = TargetPanel(2);
            var point = panel.GetType().GetMethod("SetHandFeedback");
            point.Invoke(panel, new object[] {true, false, here, false});
            yield return new WaitForSecondsRealtime(.65f);
            Assert.IsNull(right.Q<Button>("expand"));
            Assert.Less(Vector3.Distance(here, pose.position), .0001f);
            CheckHandRay(2, "edit-note");
            point.Invoke(panel, new object[] {false, false, here, false});
            yield return new WaitForSecondsRealtime(2.4f);
            Assert.IsNull(left.Q<Button>("expand"));
            Assert.AreEqual("00:00", left.Q<Label>(className: "digits").text);
            CheckHandRay(0, "toggle");
            yield return Tap("toggle", "Panel 0");
            yield return Tap("create", "Panel 0");
            yield return Tap("board-settings", "Launcher");
            yield return Tap("ambient", "Launcher");
            yield return Tap("go-back", "Launcher");
            yield return Tap("close-home", "Launcher");
            Assert.AreEqual("off", PlayerPrefs.GetString("Orbit.Ambient.v1"));
            CheckHandRay(1, "item-0");
        }
    }
}
