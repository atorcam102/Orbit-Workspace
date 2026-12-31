#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
using ByteDance.PICO.XR;
using Orbit.Core;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // PICO XR mode supplies both the ray and pinch signal in tracking space.
    // Desktop builds and the editor never call native hand APIs.
    public sealed class PicoHandInput : MonoBehaviour
    {
        private const HandAimStatus Required = HandAimStatus.AimComputed | HandAimStatus.AimRayValid;
        private readonly PinchGesture pinch = new PinchGesture();
        private Camera view;
        private SpatialPanel[] panels;
        private SpatialPanel grabbed;
        private Button aimed, pressed;
        private Vector3 grabOffset, initialHand, initialPanel;
        private System.Action gather;
        private float lastEmptyPinch = -2f;
        public Pose Origin { get; private set; } = Pose.identity;
        public bool Tracked { get; private set; }
        private bool calibrated;
        private float distance;
        private HandAimState aim;

        public void Initialize(Camera camera, SpatialPanel[] targets, System.Action gather)
        {
            if (panels != targets) ReleaseTracking();
            view = camera;
            panels = targets;
            this.gather = gather;
        }

        private void Update()
        {
            Tracked = view != null && view.stereoEnabled && TrackView();
            if (!Tracked ||
                !PXR_HandTracking.GetAimState(HandType.HandRight, ref aim) ||
                (aim.aimStatus & Required) != Required)
            {
                ReleaseTracking();
                return;
            }

            var pose = aim.aimRayPose;
            var ray = new Ray(transform.TransformPoint(Origin.position + Origin.rotation * pose.Position.ToVector3()),
                transform.TransformDirection(Origin.rotation * pose.Orientation.ToQuat() * Vector3.forward));
            var phase = pinch.Sample(true, (aim.aimStatus & HandAimStatus.AimIndexPinching) != 0);

            SpatialPanel hovered = null;
            Button button = null;
            if (grabbed == null && Physics.Raycast(ray, out var hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                foreach (var panel in panels)
                    if (panel.IsVisible && hit.transform == panel.Surface) hovered = panel;

                button = hovered?.ButtonAt(hit.point);
                bool overControl = button != null;
                if (overControl && !button.enabledInHierarchy) button = null;
                if (phase == PinchGesture.Phase.Begin) pressed = button;
                if (hovered != null && hovered.CanMove && !overControl && phase == PinchGesture.Phase.Begin)
                {
                    grabbed = hovered;
                    distance = hit.distance;
                    initialHand = ray.origin;
                    initialPanel = grabbed.Surface.localPosition;
                    grabOffset = grabbed.Surface.position - hit.point;
                }
            }
            if (phase == PinchGesture.Phase.Begin)
            {
                if (hovered == null && Time.unscaledTime - lastEmptyPinch < .65f)
                {
                    // Recover panels left outside the field of view, retaining each anchor.
                    calibrated = false;
                    gather();
                    lastEmptyPinch = -2f;
                }
                else lastEmptyPinch = hovered == null ? Time.unscaledTime : -2f;
            }

            if (button != aimed)
            {
                aimed?.RemoveFromClassList("targeted");
                aimed = button;
                aimed?.AddToClassList("targeted");
            }
            if (phase == PinchGesture.Phase.Release)
            {
                if (pressed != null && pressed == aimed && pressed.enabledInHierarchy && pressed.panel != null)
                    using (var submit = NavigationSubmitEvent.GetPooled())
                    {
                        submit.target = pressed;
                        pressed.SendEvent(submit);
                    }
                pressed = null;
            }

            if (grabbed != null)
            {
                if (phase == PinchGesture.Phase.Release) Drop(true);
                else
                {
                    float reach = Vector3.Dot(ray.origin - initialHand, ray.direction);
                    grabbed.MoveByHand(transform.InverseTransformPoint(ray.GetPoint(distance + 2f * reach) + grabOffset),
                        view.transform.localPosition);
                }
            }

            foreach (var panel in panels)
                panel.SetHandFeedback(panel == hovered, panel == grabbed);
        }

        private bool TrackView()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked ||
                !head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) ||
                !head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation)) return false;

            // Normalize floor- and device-relative origins to the same initial eye height.
            if (!calibrated)
            {
                Origin = RoomSpace.Calibrate(position, rotation);
                calibrated = true;
            }
            var headPose = new Pose(position, rotation).GetTransformedBy(Origin);
            view.transform.SetLocalPositionAndRotation(headPose.position, headPose.rotation);
            return true;
        }

        private void Drop(bool released)
        {
            var panel = grabbed;
            grabbed = null;
            panel?.FinishHandMove(initialPanel, released);
        }

        private void ReleaseTracking()
        {
            lastEmptyPinch = -2f;
            pinch.Sample(false, false);
            aimed?.RemoveFromClassList("targeted");
            aimed = pressed = null;
            Drop(false);
            if (panels == null) return;
            foreach (var panel in panels) panel.SetHandFeedback(false, false);
        }

        private void OnDisable() => ReleaseTracking();

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Tracked = false;
            ReleaseTracking();
            calibrated = false;
            PlayerPrefs.Save();
        }
    }
}
#endif
