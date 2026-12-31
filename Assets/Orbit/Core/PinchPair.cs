namespace Orbit.Core
{
    // One active pointer across two independent hands. Keep sampling the other
    // hand while a pinch owns the pointer so a held pinch can never take over.
    public sealed class PinchPair
    {
        public enum Hand { None, Left, Right }
        public enum Target { Missing, Space, Surface, Control }

        private readonly PinchGesture left = new PinchGesture();
        private readonly PinchGesture right = new PinchGesture();
        public Hand Hover { get; private set; }
        public Hand Owner { get; private set; }
        public bool Cancelled { get; private set; }

        public PinchGesture.Phase Step(Target leftTarget, bool leftDown, Target rightTarget, bool rightDown)
        {
            var a = left.Sample(leftTarget != Target.Missing, leftDown);
            var b = right.Sample(rightTarget != Target.Missing, rightDown);
            Cancelled = false;
            if (Owner != Hand.None)
            {
                bool usingLeft = Owner == Hand.Left;
                var phase = usingLeft ? a : b;
                if (phase == PinchGesture.Phase.Release)
                {
                    Cancelled = (usingLeft ? leftTarget : rightTarget) == Target.Missing;
                    Owner = Hand.None;
                    if (Cancelled) Hover = Hand.None;
                }
                return phase;
            }

            bool beginLeft = a == PinchGesture.Phase.Begin;
            bool beginRight = b == PinchGesture.Phase.Begin;
            if (beginLeft != beginRight) Hover = beginLeft ? Hand.Left : Hand.Right;
            else if (leftTarget > rightTarget) Hover = Hand.Left;
            else if (rightTarget > leftTarget) Hover = Hand.Right;
            else if (leftTarget == Target.Missing) Hover = Hand.None;
            else if (Hover == Hand.None) Hover = Hand.Right;

            if (!beginLeft && !beginRight) return PinchGesture.Phase.Idle;
            Owner = Hover;
            return PinchGesture.Phase.Begin;
        }

        public void Clear()
        {
            left.Sample(false, false);
            right.Sample(false, false);
            Hover = Owner = Hand.None;
            Cancelled = false;
        }
    }
}
