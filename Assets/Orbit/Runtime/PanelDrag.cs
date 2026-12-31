using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // A captured mouse can leave a narrow world-space collider between two frames.
    // Intersect its ray with the original plane instead of using an invalid local hit.
    internal sealed class PanelDrag
    {
        private Plane plane;
        private Camera camera;
        private Vector3 origin;
        private Vector2 local;
        private bool projected;

        public void Begin(Transform surface, Vector2 hit, int pointer)
        {
            local = hit;
            projected = false;
#if ENABLE_INPUT_SYSTEM
            if (pointer != PointerId.mousePointerId) return;
            camera = Camera.main;
            plane = new Plane(surface.forward, surface.position);
            projected = TryPoint(out origin);
#endif
        }

        public bool Delta(Transform surface, Vector2 hit, out Vector3 delta)
        {
            delta = default;
            if (projected)
            {
                if (!TryPoint(out var point)) return false;
                Vector3 world = point - origin;
                delta = surface.parent.InverseTransformVector(world);
                origin = point;
            }
            else
            {
                Vector2 difference = hit - local;
                delta = surface.localRotation * new Vector3(difference.x, -difference.y, 0) / SpatialPanel.Density;
            }
            return delta.sqrMagnitude < 100f;
        }

        private bool TryPoint(out Vector3 point)
        {
            point = default;
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || camera == null) return false;
            var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (!plane.Raycast(ray, out float distance) || distance >= 20f) return false;
            point = ray.GetPoint(distance);
            return point.sqrMagnitude < 10000f;
#else
            return false;
#endif
        }
    }
}
