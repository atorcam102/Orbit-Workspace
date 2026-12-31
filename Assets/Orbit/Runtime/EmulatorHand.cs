using UnityEngine;

namespace Orbit.Runtime
{
    // PICO Emulator 6.3.x reports a computed position and analogue pressure
    // even when it supplies neither a valid aim rotation nor fingertip joints.
    // Only the emulator adapter invokes this path. All positions are in world space.
    internal sealed class EmulatorHand
    {
        private bool held;

        internal Ray? Point(Vector3 eye, Vector3 hand, float pressure, out bool down)
        {
            var vector = hand - eye;
            float length = vector.sqrMagnitude;
            if (!(length > .01f && length < 2.25f && pressure >= 0 && pressure <= 1))
            {
                down = held = false;
                return null;
            }
            // The simulator rests at 0.6 and squeezes to 1.0. Hysteresis keeps
            // transitions between them from generating extra clicks.
            down = held = pressure >= (held ? .75f : .9f);
            return new Ray(hand, vector.normalized);
        }

        internal void Reset() => held = false;
    }
}
