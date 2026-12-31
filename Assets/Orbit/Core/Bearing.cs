using System;

namespace Orbit.Core
{
    // Direction in the viewer's own frame. Behind the user, prioritize turning
    // around over vertical corrections. Distances are straight-line estimates.
    public readonly struct Bearing
    {
        public readonly float Meters, Degrees;
        public readonly bool Arrived, Behind, Centered;

        public Bearing(float right, float up, float forward)
        {
            Meters = (float)Math.Sqrt(right * right + up * up + forward * forward);
            Arrived = Meters <= .55f;
            Behind = forward < 0;
            Centered = forward > 0 && right * right + up * up < forward * forward * .0144f;
            Degrees = Behind ? (right < 0 ? 180 : 0) :
                (float)(-Math.Atan2(up, right) * 180 / Math.PI);
        }
    }
}
