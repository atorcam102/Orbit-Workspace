using System;

namespace Orbit.Core
{
    // UTC deadlines survive suspend and process restarts. A pause stores a duration instead.
    [Serializable]
    public sealed class Countdown
    {
        public const int Limit = 99;
        public const int MaxSeconds = Limit * 60 + 59;
        public int minutes;
        // Existing saves contain only whole minutes and seconds. Missing fields
        // deserialize to zero, preserving their duration and UTC deadline.
        public int secondsPart;
        public int roundingMs;
        public int remaining;
        public long due;
        public bool paused;
        public int preset;
        public string source;
        public string caption;
        public string captionEs;
        // A step can borrow this clock without replacing the user's manual duration.
        public int manualMinutes;

        public Countdown(int minutes) => Reset(minutes);
        public bool Running => due > 0;
        public bool Ready => !Running && !paused;
        public int DurationSeconds => minutes * 60 + secondsPart;
        private long Left(long unixMs) => Running
            ? Math.Max(0, Math.Min(DurationSeconds * 1000L, due * 1000L - roundingMs - unixMs))
            : remaining * 1000L - roundingMs;
        public int Seconds(long now) => SecondsAt(now * 1000L);
        public int SecondsAt(long unixMs) => (int)((Left(unixMs) + 999) / 1000);
        public long NextChange(long unixMs)
        {
            long left = Left(unixMs);
            return Running && left > 0 ? unixMs + (left - 1) % 1000 + 1 : long.MaxValue;
        }

        public void Toggle(long now) => ToggleAt(now * 1000L);

        private void StartAt(long unixMs, long milliseconds)
        {
            long deadline = unixMs + milliseconds;
            due = (deadline + 999) / 1000;
            roundingMs = (int)(due * 1000L - deadline);
            paused = false;
        }

        public void ToggleAt(long unixMs)
        {
            long left = Left(unixMs);
            if (Running)
            {
                if (left == 0) { Dismiss(); return; }
                remaining = (int)((left + 999) / 1000);
                roundingMs = (int)(remaining * 1000L - left);
                due = 0;
                paused = true;
            }
            else StartAt(unixMs, left);
        }

        public void Reset(int duration) => ResetSeconds(Math.Max(1, Math.Min(Limit, duration)) * 60);

        public void ResetSeconds(int seconds)
        {
            remaining = Math.Max(1, Math.Min(MaxSeconds, seconds));
            minutes = remaining / 60;
            secondsPart = remaining % 60;
            roundingMs = 0;
            due = 0;
            paused = false;
            source = caption = captionEs = "";
            manualMinutes = 0;
        }

        public void Dismiss() => ResetSeconds(manualMinutes > 0 ? manualMinutes * 60 : DurationSeconds);

        public void AddMinute(long now) => AddMinuteAt(now * 1000L);

        public void AddMinuteAt(long unixMs)
        {
            if (minutes >= Limit) return;
            long left = Left(unixMs);
            minutes++;
            if (Running) StartAt(unixMs, left + 60000);
            else remaining += 60;
        }

        public bool Valid => minutes >= 0 && minutes <= Limit && secondsPart >= 0 &&
            secondsPart < 60 && remaining > 0 && remaining <= DurationSeconds &&
            roundingMs >= 0 && roundingMs < 1000 && (!Ready || roundingMs == 0) &&
            due >= 0 && due <= 253402300800L && !(Running && paused) &&
            (source == null || source.Length <= 40) &&
            (caption == null || caption.Length <= Routine.TitleLimit) &&
            (captionEs == null || captionEs.Length <= Routine.TitleLimit) &&
            manualMinutes >= 0 && manualMinutes <= Limit && preset >= 0 && preset < 6;
    }
}
