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
    }
}
