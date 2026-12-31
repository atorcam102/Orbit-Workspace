using System;
using Orbit.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Orbit.Runtime
{
    // One foreground take or playback at a time. Nothing touches a microphone until Record is pressed.
    internal sealed class VoiceMemo : IDisposable
    {
        public enum Result { Started, Permission, Unavailable }
        private AudioClip recording;
        private AudioSource speaker;
        private int frames;
        private float start;
        public bool Recording => recording != null;
        public bool Playing => speaker != null;
        public float Elapsed => Recording ? frames / (float)recording.frequency : 0f;
        public float Played => Playing ? speaker.time : 0f;

        public Result Begin()
        {
            Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
                return Result.Permission;
            }
#endif
            try
            {
                if (Microphone.devices.Length == 0) return Result.Unavailable;
                recording = Microphone.Start(null, false, VoiceWave.Limit + 1, VoiceWave.Rate);
                if (recording == null) return Result.Unavailable;
                start = Time.realtimeSinceStartup;
                frames = 0;
                return Result.Started;
            }
            catch (Exception ex) when (ex is UnityException || ex is ArgumentException || ex is InvalidOperationException)
            {
                Stop();
                return Result.Unavailable;
            }
        }

        public bool Finished()
        {
            if (!Recording) return false;
            frames = Mathf.Min(Mathf.Max(frames, Microphone.GetPosition(null)), recording.frequency * VoiceWave.Limit);
            float duration = Time.realtimeSinceStartup - start;
            return Elapsed >= VoiceWave.Limit || duration >= VoiceWave.Limit + 1 ||
                (duration > 1 && !Microphone.IsRecording(null));
        }

        public VoiceWave Finish()
        {
            if (!Recording) return null;
            try
            {
                Finished();
                if (frames < recording.frequency / 4) return null;
                var samples = new float[frames * recording.channels];
                if (!recording.GetData(samples, 0)) return null;
                return VoiceWave.Capture(recording.frequency, recording.channels, samples);
            }
            catch (Exception ex) when (LocalMedia.FileError(ex) || ex is UnityException || ex is ArgumentException)
            {
                return null;
            }
            finally { Stop(); }
        }

        public bool Play(VoiceWave wave, Transform panel, bool spatial)
        {
            Stop();
            var clip = AudioClip.Create("Orbit voice note", wave.Samples.Length, 1, wave.Frequency, false);
            if (!clip.SetData(wave.Samples, 0))
            {
                UnityEngine.Object.Destroy(clip);
                return false;
            }
            speaker = panel.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = spatial ? .72f : 0f;
            speaker.minDistance = 1.5f;
            speaker.dopplerLevel = 0;
            speaker.clip = clip;
            speaker.Play();
            return true;
        }

        public bool PlaybackEnded => Playing && !speaker.isPlaying;

        public void Stop()
        {
            if (recording != null)
            {
                Microphone.End(null);
                UnityEngine.Object.Destroy(recording);
                recording = null;
            }
            if (speaker != null)
            {
                speaker.Stop();
                UnityEngine.Object.Destroy(speaker.clip);
                UnityEngine.Object.Destroy(speaker);
                speaker = null;
            }
        }

        public void Dispose() => Stop();
    }
}
