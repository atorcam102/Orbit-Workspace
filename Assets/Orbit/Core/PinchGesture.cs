namespace Orbit.Core
{
    // Tracking can return while the user's fingers are already touching.
    // Require an observed open hand before accepting each new grab.
    public sealed class PinchGesture
    {
        public enum Phase { Idle, Begin, Hold, Release }

        private bool armed;
        private bool held;

        public Phase Sample(bool tracked, bool pinching)
        {
            if (!tracked || !pinching)
            {
                armed = tracked;
                bool released = held;
                held = false;
                return released ? Phase.Release : Phase.Idle;
            }
            if (held) return Phase.Hold;
            if (!armed) return Phase.Idle;
            armed = false;
            held = true;
            return Phase.Begin;
        }
    }
}
