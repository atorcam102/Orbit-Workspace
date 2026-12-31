using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Pointer input is isolated from the tools. A tracked grab can drive MoveTo directly.
    public sealed class SpatialPanel
    {
        public const float Density = 600f;
        private readonly Transform pose;
        private readonly Vector3 home;
        private readonly Quaternion rotation;
        private Vector2 grabPoint;
        private int pointer = -1;
        public VisualElement Body { get; }

        public SpatialPanel(Transform parent, PanelSettings settings, StyleSheet style,
            string title, string icon, string badge, int side)
        {
            home = new Vector3(side * 0.99f, 1.5f, side == 0 ? 2f : 1.91f);
            rotation = Quaternion.Euler(0, side * 20, 0);
            var go = new GameObject(title);
            go.SetActive(false);
            pose = go.transform;
            pose.SetParent(parent, false);
            // Runtime PanelSettings defaults to 100 pixels per unit and auto-fit colliders.
            pose.localScale = Vector3.one * (100f / Density);
            Reset();

            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = side == 0 ? new Vector2(684, 608) : new Vector2(456, 528);
            document.pivotReferenceSize = PivotReferenceSize.Layout;
            document.pivot = Pivot.Center;
            go.SetActive(true);

            VisualElement root = document.rootVisualElement;
            root.styleSheets.Add(style);
            var frame = Ui.Box(root, "frame");
            frame.AddToClassList(side == 0 ? "editor" : side < 0 ? "terminal" : "assistant");
            var header = Ui.Box(frame, "header");
            Ui.Label(header, icon, "icon");
            Ui.Label(header, title, "title");
            Ui.Label(header, badge, "badge");
            Ui.Label(header, "•••", "grip");
            Body = Ui.Box(frame, "body");

            header.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || pointer != -1) return;
                pointer = e.pointerId;
                grabPoint = e.localPosition;
                header.CapturePointer(pointer);
                frame.AddToClassList("moving");
            });
            header.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pointer != e.pointerId || !header.HasPointerCapture(pointer)) return;
                // Because the header moves beneath the pointer, each delta is relative
                // to the original point on the moving surface, not the previous event.
                Vector2 delta = (Vector2)e.localPosition - grabPoint;
                MoveTo(pose.localPosition + pose.localRotation * new Vector3(delta.x, -delta.y, 0) / Density);
            });
            header.RegisterCallback<PointerUpEvent>(e =>
            {
                if (pointer == e.pointerId) header.ReleasePointer(pointer);
            });
            header.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (pointer != e.pointerId) return;
                frame.RemoveFromClassList("moving");
                pointer = -1;
            });
            header.RegisterCallback<WheelEvent>(e =>
            {
                MoveTo(pose.localPosition + Vector3.forward * Mathf.Sign(e.delta.y) * 0.09f);
                e.StopPropagation();
            });
        }

        public void MoveTo(Vector3 point)
        {
            pose.localPosition = new Vector3(Mathf.Clamp(point.x, -1.65f, 1.65f),
                Mathf.Clamp(point.y, 0.9f, 2.1f), Mathf.Clamp(point.z, 1.38f, 3.2f));
        }

        public void Reset() => pose.SetLocalPositionAndRotation(home, rotation);
        public void Focus() => pose.SetLocalPositionAndRotation(new Vector3(0, 1.5f, 1.45f), Quaternion.identity);
    }
}
