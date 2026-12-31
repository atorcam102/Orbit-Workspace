using UnityEngine;

namespace Orbit.Runtime
{
    internal static class RoomSpace
    {
        // Camera, hand rays, image poses and spatial anchors must all use this origin.
        public static Pose Calibrate(Vector3 head, Quaternion orientation)
        {
            Vector3 forward = Vector3.ProjectOnPlane(orientation * Vector3.forward, Vector3.up);
            var inverseYaw = forward.sqrMagnitude < .0001f ? Quaternion.identity
                : Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
            return new Pose(Vector3.up * 1.5f - inverseYaw * head, inverseYaw);
        }

        public static Pose ToTracking(Pose workspace, Pose origin)
        {
            var inverse = Quaternion.Inverse(origin.rotation);
            return new Pose(inverse * (workspace.position - origin.position), inverse * workspace.rotation);
        }

        // Unlike the desktop camera, a person can walk and turn through 360 degrees.
        // Bound reach from the current eyes and leave the panel upright after release.
        public static Pose InReach(Vector3 requested, Vector3 eyes, Quaternion fallback)
        {
            var delta = requested - eyes;
            if (delta.sqrMagnitude < .0001f) delta = fallback * Vector3.forward;
            var forward = Vector3.ProjectOnPlane(delta, Vector3.up);
            var rotation = forward.sqrMagnitude < .0001f ? fallback : Quaternion.LookRotation(forward);
            return new Pose(eyes + delta.normalized * Mathf.Clamp(delta.magnitude, .75f, 4.5f), rotation);
        }

        public static bool Valid(Pose pose)
        {
            float length = Quaternion.Dot(pose.rotation, pose.rotation);
            return pose.position.sqrMagnitude < 1000f * 1000f && length > .97f && length < 1.03f;
        }
    }
}
