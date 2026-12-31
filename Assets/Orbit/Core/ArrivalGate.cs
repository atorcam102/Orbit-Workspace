namespace Orbit.Core
{
    // A crossing is eligible only after a stable visit outside the outer radius.
    // Losing an anchor interrupts a dwell. It cannot create a new arrival.
    public sealed class ArrivalGate
    {
        private bool sampled, inside;
        private float dwell;
        public bool Outside => sampled && !inside;

        public void Reset()
        {
            sampled = inside = false;
            dwell = 0;
        }

        public bool Sample(bool located, float meters, float radius, float elapsed)
        {
            if (!located || !(meters >= 0 && meters < 1000 && radius > 0 && radius <= 10))
            {
                dwell = 0;
                return false;
            }
            if (!sampled)
            {
                inside = meters <= radius;
                sampled = true;
                return false;
            }
            bool crossing = inside ? meters > radius + .35f : meters <= radius;
            if (!crossing) { dwell = 0; return false; }
            // A resumed app or single slow frame does not count as a sustained crossing.
            if (elapsed > 0) dwell += System.Math.Min(elapsed, .15f);
            if (dwell < (inside ? .55f : .32f)) return false;
            dwell = 0;
            inside = !inside;
            return inside;
        }
    }
}
