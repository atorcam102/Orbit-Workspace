using System;

namespace Orbit.Core
{
    // Require a deliberate look to expand, then give the user time to move between controls.
    public sealed class AttentionGate
    {
        public const float Idle = 4f, Dwell = .38f;
        private float idle, looking;
        public bool Folded { get; private set; }

        public void Reset()
        {
            Folded = false;
            idle = looking = 0;
        }

        public bool Step(bool protectedNow, bool pointed, float alignment, float elapsed)
        {
            if (protectedNow)
            {
                Reset();
                return false;
            }
            float dt = float.IsNaN(elapsed) ? 0f : Math.Min(.15f, Math.Max(0, elapsed));
            // ~10 degrees to open, ~15 to close. Direction comes from the headset pose, not eye data.
            bool attention = pointed || alignment >= (Folded ? .985f : .966f);
            if (Folded)
            {
                looking = attention ? looking + dt : 0f;
                if (looking >= Dwell) Reset();
            }
            else
            {
                idle = attention ? 0f : idle + dt;
                if (idle >= Idle) Folded = true;
            }
            return Folded;
        }
    }
}
