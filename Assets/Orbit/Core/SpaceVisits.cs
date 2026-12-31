using System;

namespace Orbit.Core
{
    // One sustained crossing per visit. A manual selection wins until the
    // person leaves the area. A missing position is never evidence of leaving.
    public sealed class SpaceVisits
    {
        public const int Limit = 8;
        public const float Enter = 1.15f, Leave = 1.60f;
        private readonly bool[] ready = new bool[Limit], known = new bool[Limit];
        private int candidate = -1;
        private float dwell;

        public void Pause()
        {
            candidate = -1;
            dwell = 0;
        }

        public void Reset(int index)
        {
            Pause();
            known[index] = ready[index] = false;
        }

        public int Step(float[] distances, int current, float elapsed)
        {
            float best = Enter;
            int next = -1;
            for (int i = 0; i < Math.Min(distances.Length, Limit); i++)
            {
                float distance = distances[i];
                if (!(distance >= 0 && distance < 1000)) continue;
                if (!known[i] || distance >= Leave)
                {
                    known[i] = true;
                    ready[i] = distance >= Leave;
                }
                if (current == i && distance < Enter) ready[i] = false;
                if (ready[i] && distance < best)
                {
                    next = i;
                    best = distance;
                }
            }
            if (next < 0) { Pause(); return -1; }
            if (candidate != next) { candidate = next; dwell = 0; }
            dwell += Math.Min(.25f, Math.Max(0, elapsed));
            if (dwell < .8f) return -1;
            for (int i = 0; i < Math.Min(distances.Length, Limit); i++)
                if (distances[i] >= 0 && distances[i] < Leave) ready[i] = false;
            Pause();
            return next;
        }
    }
}
