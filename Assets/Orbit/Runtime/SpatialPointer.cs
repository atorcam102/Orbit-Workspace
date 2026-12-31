using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Keep XR APIs at the boundary. Rays from a headset and rays in the Unity
    // player checks use this same hit test, focus, submit and drag path.
    internal sealed class SpatialPointer
    {
        private readonly Transform origin, eyes;
        private readonly SpatialPanel[] panels;
        private readonly Action gather;
        private readonly PinchPair hands = new PinchPair();
        private SpatialPanel grabbed;
        private Button aimed, pressed;
        private Vector3 grabOffset, initialHand, initialPanel;
        private float distance, lastEmptyPinch;
        private PinchPair.Hand lastEmptyHand;

        public SpatialPointer(Transform origin, Transform eyes, SpatialPanel[] panels, Action gather)
        {
            this.origin = origin;
            this.eyes = eyes;
            this.panels = panels;
            this.gather = gather;
        }

        private struct Hit
        {
            public Ray ray;
            public RaycastHit contact;
            public SpatialPanel panel;
            public Button button;
            public PinchPair.Target target;
        }

        private Hit Trace(Ray? ray)
        {
            if (!ray.HasValue) return default;
            var hit = new Hit { ray = ray.Value, target = PinchPair.Target.Space };
            if (grabbed != null || !Physics.Raycast(hit.ray, out hit.contact, 6f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return hit;
            foreach (var panel in panels)
            {
                if (!panel.IsVisible || hit.contact.transform != panel.Surface) continue;
                hit.panel = panel;
                hit.button = panel.ButtonAt(hit.contact.point);
                hit.target = hit.button?.enabledInHierarchy == true ? PinchPair.Target.Control : PinchPair.Target.Surface;
                break;
            }
            return hit;
        }

        public void Step(Ray? leftRay, bool leftDown, Ray? rightRay, bool rightDown, float now)
        {
            var left = Trace(leftRay);
            var right = Trace(rightRay);
            var phase = hands.Step(left.target, leftDown, right.target, rightDown);
            if (hands.Cancelled || hands.Hover == PinchPair.Hand.None)
            {
                ClearTargets();
                return;
            }

            var hit = hands.Hover == PinchPair.Hand.Left ? left : right;
            var button = hit.target == PinchPair.Target.Control ? hit.button : null;
            if (button != aimed)
            {
                aimed?.RemoveFromClassList("targeted");
                aimed = button;
                aimed?.AddToClassList("targeted");
            }

            if (phase == PinchGesture.Phase.Begin)
            {
                pressed = button;
                if (hit.panel == null)
                {
                    if (lastEmptyHand == hands.Hover && now - lastEmptyPinch <= .65f)
                    {
                        lastEmptyHand = PinchPair.Hand.None;
                        gather();
                    }
                    else
                    {
                        lastEmptyHand = hands.Hover;
                        lastEmptyPinch = now;
                    }
                }
                else
                {
                    lastEmptyHand = PinchPair.Hand.None;
                    // A disabled control must not become an accidental drag handle.
                    if (hit.button == null && hit.panel.CanMove)
                    {
                        grabbed = hit.panel;
                        distance = hit.contact.distance;
                        initialHand = hit.ray.origin;
                        initialPanel = grabbed.Surface.localPosition;
                        grabOffset = grabbed.Surface.position - hit.contact.point;
                    }
                }
            }

            if (grabbed != null)
            {
                if (phase == PinchGesture.Phase.Release) Drop(true);
                else if (phase == PinchGesture.Phase.Hold)
                {
                    float reach = Vector3.Dot(hit.ray.origin - initialHand, hit.ray.direction);
                    var point = hit.ray.GetPoint(Mathf.Max(.1f, distance + 2f * reach)) + grabOffset;
                    grabbed.MoveByHand(origin.InverseTransformPoint(point), eyes.localPosition);
                }
            }

            foreach (var panel in panels)
                panel.SetHandFeedback(panel == hit.panel, panel == grabbed, hit.contact.point, hands.Owner != PinchPair.Hand.None);

            if (phase != PinchGesture.Phase.Release) return;
            var submitTo = pressed;
            pressed = null;
            if (submitTo == null || submitTo != aimed || !submitTo.enabledInHierarchy || submitTo.panel == null) return;
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = submitTo;
                submitTo.SendEvent(submit);
            }
        }

        private void Drop(bool released)
        {
            var panel = grabbed;
            grabbed = null;
            panel?.FinishHandMove(initialPanel, released);
        }

        private void ClearTargets()
        {
            lastEmptyHand = PinchPair.Hand.None;
            aimed?.RemoveFromClassList("targeted");
            aimed = pressed = null;
            Drop(false);
            foreach (var panel in panels) panel.SetHandFeedback(false, false);
        }

        internal void Reset()
        {
            hands.Clear();
            ClearTargets();
        }
    }
}
