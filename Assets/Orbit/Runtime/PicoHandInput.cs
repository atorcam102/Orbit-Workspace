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
        private Vector3 originOffset, grabOffset;
        private bool calibrated;
        private float distance;
        private HandAimState aim;

        public void Initialize(Camera camera, SpatialPanel[] targets)
        {
            view = camera;
            panels = targets;
        }

        private void Update()
        {
            if (view == null || !view.stereoEnabled || !TrackView() ||
                !PXR_HandTracking.GetAimState(HandType.HandRight, ref aim) ||
                (aim.aimStatus & Required) != Required)
            {
                ReleaseTracking();
                return;
            }

            var pose = aim.aimRayPose;
            var ray = new Ray(transform.TransformPoint(originOffset + pose.Position.ToVector3()),
                transform.TransformDirection(pose.Orientation.ToQuat() * Vector3.forward));
            var phase = pinch.Sample(true, (aim.aimStatus & HandAimStatus.AimIndexPinching) != 0);

            SpatialPanel hovered = null;
            Button button = null;
            if (grabbed == null && Physics.Raycast(ray, out var hit, 6f, ~0, QueryTriggerInteraction.Collide))
            {
                foreach (var panel in panels)
                    if (hit.transform == panel.Surface) hovered = panel;

                button = hovered?.ButtonAt(hit.point);
                bool overControl = button != null;
                if (overControl && !button.enabledInHierarchy) button = null;
                if (phase == PinchGesture.Phase.Begin) pressed = button;
                if (hovered != null && !overControl && phase == PinchGesture.Phase.Begin)
                {
                    grabbed = hovered;
                    distance = hit.distance;
                    grabOffset = grabbed.Surface.position - hit.point;
                }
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
                if (phase == PinchGesture.Phase.Release) Drop();
                else grabbed.MoveTo(transform.InverseTransformPoint(ray.GetPoint(distance) + grabOffset));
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
                originOffset = Vector3.up * 1.5f - position;
                calibrated = true;
            }
            view.transform.SetLocalPositionAndRotation(originOffset + position, rotation);
            return true;
        }

        private void Drop()
        {
            grabbed?.SavePosition();
            grabbed = null;
        }

        private void ReleaseTracking()
        {
            pinch.Sample(false, false);
            aimed?.RemoveFromClassList("targeted");
            aimed = pressed = null;
            Drop();
            if (panels == null) return;
            foreach (var panel in panels) panel.SetHandFeedback(false, false);
        }

        private void OnDisable() => ReleaseTracking();

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            ReleaseTracking();
            calibrated = false;
            PlayerPrefs.Save();
        }
    }
}
#endif
