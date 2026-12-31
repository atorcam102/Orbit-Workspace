using System;

namespace Orbit.Core
{
    // UTC deadlines survive suspend and process restarts. A pause stores a duration instead.
    [Serializable]
    public sealed class Countdown
    {
        public const int Limit = 99;
        public int minutes;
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
        public int Seconds(long now) => Running
            ? (int)Math.Max(0, Math.Min(minutes * 60L, due - now)) : remaining;

        public void Toggle(long now)
        {
            if (Running)
            {
                remaining = Seconds(now);
                if (remaining == 0) { Dismiss(); return; }
                due = 0;
                paused = true;
            }
            else
            {
                due = now + remaining;
                paused = false;
            }
        }

        public void Reset(int duration)
        {
            minutes = Math.Max(1, Math.Min(Limit, duration));
            remaining = minutes * 60;
            due = 0;
            paused = false;
            source = caption = captionEs = "";
            manualMinutes = 0;
        }

        public void Dismiss() => Reset(manualMinutes > 0 ? manualMinutes : minutes);

        public void AddMinute(long now)
        {
            if (minutes >= Limit) return;
            minutes++;
            if (Running) due = Math.Max(now, due) + 60;
            else remaining += 60;
        }

        public bool Valid => minutes >= 1 && minutes <= Limit && remaining > 0 &&
            remaining <= minutes * 60 && due >= 0 && !(Running && paused) &&
            (source == null || source.Length <= 40) &&
            (caption == null || caption.Length <= Routine.TitleLimit) &&
            (captionEs == null || captionEs.Length <= Routine.TitleLimit) &&
            manualMinutes >= 0 && manualMinutes <= Limit && preset >= 0 && preset < 6;
    }
}
