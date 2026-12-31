#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
using ByteDance.PICO.XR;
using UnityEngine;
using UnityEngine.XR;

namespace Orbit.Runtime
{
    // PICO XR mode supplies both the ray and pinch signal in tracking space.
    // Desktop builds and the editor never call native hand APIs.
    public sealed class PicoHandInput : MonoBehaviour
    {
        private const HandAimStatus Required = HandAimStatus.AimComputed | HandAimStatus.AimRayValid;
        private Camera view;
        private SpatialPointer pointer;
        public Pose Origin { get; private set; } = Pose.identity;
        public bool Tracked { get; private set; }
        private bool calibrated;

        public void Initialize(Camera camera, SpatialPanel[] targets, System.Action gather)
        {
            pointer?.Reset();
            view = camera;
            pointer = new SpatialPointer(transform, view.transform, targets, () =>
            {
                calibrated = false;
                gather();
            });
        }

        private void Update()
        {
            Tracked = view != null && view.stereoEnabled && TrackView();
            if (!Tracked)
            {
                pointer?.Reset();
                return;
            }

            var left = Aim(HandType.HandLeft, out bool leftDown);
            var right = Aim(HandType.HandRight, out bool rightDown);
            pointer.Step(left, leftDown, right, rightDown, Time.unscaledTime);
        }

        private Ray? Aim(HandType hand, out bool down)
        {
            down = false;
            var aim = default(HandAimState);
            if (!PXR_HandTracking.GetAimState(hand, ref aim) || (aim.aimStatus & Required) != Required)
                return null;
            var pose = aim.aimRayPose;
            var rayPose = new Pose(pose.Position.ToVector3(), pose.Orientation.ToQuat());
            if (!RoomSpace.Valid(rayPose)) return null;
            down = (aim.aimStatus & HandAimStatus.AimIndexPinching) != 0;
            rayPose = rayPose.GetTransformedBy(Origin);
            return new Ray(transform.TransformPoint(rayPose.position),
                transform.TransformDirection(rayPose.rotation * Vector3.forward));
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

        private void OnDisable()
        {
            pointer?.Reset();
            Tracked = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Tracked = false;
            pointer?.Reset();
            calibrated = false;
            PlayerPrefs.Save();
        }
    }
}
#endif
