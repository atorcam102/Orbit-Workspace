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
        private bool calibrated, emulator;
        private readonly EmulatorHand leftHand = new EmulatorHand();
        private readonly EmulatorHand rightHand = new EmulatorHand();
        private static Camera startup;

        // The PICO loader can send app events before the first scene starts.
        // Give it one manager with the actual eye camera before those callbacks.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void PrepareCamera()
        {
            var go = new GameObject("Orbit XR camera") { tag = "MainCamera" };
            DontDestroyOnLoad(go);
            startup = go.AddComponent<Camera>();
            if (FindAnyObjectByType<PXR_Manager>() == null) go.AddComponent<PXR_Manager>();
        }

        internal static Camera TakeCamera()
        {
            if (startup == null) PrepareCamera();
            var camera = startup;
            startup = null;
            return camera;
        }

        private void Awake()
        {
            string model = SystemInfo.deviceModel;
            emulator = model.StartsWith("Pico swan_", System.StringComparison.OrdinalIgnoreCase) &&
                model.EndsWith("_x86_64", System.StringComparison.OrdinalIgnoreCase);
        }

        public void Initialize(Camera camera, SpatialPanel[] targets, System.Action gather)
        {
            pointer?.Reset();
            view = camera;
            // Gather already places panels relative to the current eyes. Recalibrating
            // on the next frame would rotate them a second time and shift the room.
            pointer = new SpatialPointer(transform, view.transform, targets, gather);
        }

        private void Update()
        {
            Tracked = view != null && view.stereoEnabled && TrackView();
            if (!Tracked)
            {
                ResetHands();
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
            var simulated = hand == HandType.HandLeft ? leftHand : rightHand;
            if (!PXR_HandTracking.GetAimState(hand, ref aim) || (aim.aimStatus & HandAimStatus.AimComputed) == 0)
            {
                simulated.Reset();
                return null;
            }
            var pose = aim.aimRayPose;
            if ((aim.aimStatus & Required) != Required)
            {
                if (!emulator)
                    return null;
                var point = transform.TransformPoint(Origin.position + Origin.rotation * pose.Position.ToVector3());
                Vector3 eye = view.GetStereoViewMatrix(Camera.StereoscopicEye.Left).inverse.GetColumn(3);
                return simulated.Point(eye, point, aim.touchStrengthRay, out down);
            }
            simulated.Reset();
            var rayPose = new Pose(pose.Position.ToVector3(), pose.Orientation.ToQuat());
            if (!RoomSpace.Valid(rayPose)) return null;
            down = (aim.aimStatus & (HandAimStatus.AimIndexPinching | HandAimStatus.AimRayTouched)) != 0;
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

        private void ResetHands()
        {
            leftHand.Reset();
            rightHand.Reset();
            pointer?.Reset();
        }

        private void OnDisable()
        {
            ResetHands();
            Tracked = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            Tracked = false;
            ResetHands();
            calibrated = false;
            PlayerPrefs.Save();
        }
    }
}
#endif
