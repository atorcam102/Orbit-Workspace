using System;

namespace Orbit.Core
{
    [Serializable]
    public sealed class Countdown
    {
        public int minutes;
        public int remaining;
        public long due;

        public Countdown(int minutes) => Reset(minutes);
        public bool Running => due > 0;
        public int Seconds(long now) => Running
            ? (int)Math.Max(0, Math.Min(minutes * 60L, due - now)) : remaining;

        public void Toggle(long now)
        {
            if (Running)
            {
                remaining = Seconds(now);
                due = 0;
            }
            else due = now + remaining;
            if (remaining == 0) Reset(minutes);
        }

        public void Reset(int duration)
        {
            minutes = Math.Max(1, Math.Min(99, duration));
            remaining = minutes * 60;
            due = 0;
        }

        public bool Valid => minutes >= 1 && minutes <= 99 &&
            remaining > 0 && remaining <= minutes * 60 && due >= 0;
    }

    [Serializable]
    public sealed class RoutineState
    {
        public const int Count = 3;
        public const int Steps = 5;
        public int selected;
        public int[] progress = new int[Count];
        public Countdown[] timers = { new Countdown(3), new Countdown(10) };
        public bool spanish;

        public int Current => progress[selected];
        public bool Complete => Current == Steps;
        public void Advance() => progress[selected] = Complete ? 0 : Current + 1;
        public void Back() => progress[selected] = Math.Max(0, Current - 1);

        public bool Valid => selected >= 0 && selected < Count &&
            progress != null && progress.Length == Count &&
            Array.TrueForAll(progress, x => x >= 0 && x <= Steps) &&
            timers != null && timers.Length == 2 &&
            Array.TrueForAll(timers, x => x != null && x.Valid);
    }
}
