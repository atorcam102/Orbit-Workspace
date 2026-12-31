using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Both desktop drags and tracked hand grabs share movement bounds and storage.
    public sealed class SpatialPanel
    {
        public const float Density = 600f;
        private readonly Transform pose;
        public Transform Surface => pose;
        private readonly VisualElement frame;
        private readonly Vector3 home;
        private readonly Quaternion rotation;
        private readonly string layoutKey;
        private Vector3 position;
        public bool IsFocused { get; private set; }
        private Vector2 grabPoint;
        private int pointer = -1;
        public VisualElement Body { get; }

        public SpatialPanel(Transform parent, PanelSettings settings, StyleSheet style,
            string title, string icon, string badge, int side, string layout = "Panel")
        {
            bool daily = layout == "Daily";
            home = new Vector3(side * (daily ? 1.045f : 0.99f), 1.5f, side == 0 ? 2f : daily ? 1.99f : 1.91f);
            rotation = Quaternion.Euler(0, side * (daily ? 24 : 20), 0);
            var go = new GameObject(title);
            go.SetActive(false);
            pose = go.transform;
            pose.SetParent(parent, false);
            // Runtime PanelSettings defaults to 100 pixels per unit and auto-fit colliders.
            pose.localScale = Vector3.one * (100f / Density);
            layoutKey = $"Orbit.{layout}.v1.{side}";
            Vector3 restored = home;
            if (PlayerPrefs.HasKey(layoutKey))
            {
                try { restored = JsonUtility.FromJson<Vector3>(PlayerPrefs.GetString(layoutKey)); }
                catch (System.ArgumentException) { restored = home; }
            }
            pose.localRotation = rotation;
            MoveTo(IsValid(restored) ? restored : home);

            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = daily
                ? (side == 0 ? new Vector2(752, 692) : new Vector2(420, 562))
                : (side == 0 ? new Vector2(684, 608) : new Vector2(456, 528));
            document.pivotReferenceSize = PivotReferenceSize.Layout;
            document.pivot = Pivot.Center;
            go.SetActive(true);

            VisualElement root = document.rootVisualElement;
            root.styleSheets.Add(style);
            frame = Ui.Box(root, "frame");
            if (daily)
            {
                root.styleSheets.Add(Resources.Load<StyleSheet>("Daily"));
                frame.AddToClassList("daily");
                frame.AddToClassList(side == 0 ? "guide" : side < 0 ? "left-clock" : "right-clock");
            }
            else frame.AddToClassList(side == 0 ? "editor" : side < 0 ? "terminal" : "assistant");
            var header = Ui.Box(frame, "header");
            if (daily) Ui.Box(header, "handle").pickingMode = PickingMode.Ignore;
            else
            {
                Ui.Label(header, icon, "icon");
                Ui.Label(header, title, "title");
                Ui.Label(header, badge, "badge");
                Ui.Label(header, "•••", "grip");
            }
            Header = header;
            Body = Ui.Box(frame, "body");

            header.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || pointer != -1 || e.target is Button || IsFocused) return;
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
                SavePosition();
            });
            header.RegisterCallback<WheelEvent>(e =>
            {
                if (IsFocused) return;
                MoveTo(pose.localPosition + Vector3.forward * Mathf.Sign(e.delta.y) * 0.09f);
                SavePosition();
                e.StopPropagation();
            });
        }

        public VisualElement Header { get; }
        public void InvalidateButtons() => buttons = null;
        public Button ButtonAt(Vector3 hit)
        {
            var local = pose.InverseTransformPoint(hit);
            var pixel = frame.contentRect.center + new Vector2(local.x, -local.y) * 100f;
            buttons ??= frame.Query<Button>(className: "action").ToList();
            foreach (var target in buttons)
                if (target.panel != null && target.resolvedStyle.display != DisplayStyle.None &&
                    target.visible && target.ContainsPoint(frame.ChangeCoordinatesTo(target, pixel)))
                    return target;
            return null;
        }

        private System.Collections.Generic.List<Button> buttons;

        public void SetHandFeedback(bool hover, bool grabbed)
        {
            frame.EnableInClassList("aimed", hover);
            frame.EnableInClassList("moving", grabbed || pointer != -1);
        }

        public void MoveTo(Vector3 point)
        {
            pose.localPosition = new Vector3(Mathf.Clamp(point.x, -1.65f, 1.65f),
                Mathf.Clamp(point.y, 0.9f, 2.1f), Mathf.Clamp(point.z, 1.38f, 3.2f));
            if (!IsFocused) position = pose.localPosition;
        }

        private static bool IsValid(Vector3 value) =>
            Mathf.Abs(value.x) <= 1.65f && value.y >= 0.9f && value.y <= 2.1f &&
            value.z >= 1.38f && value.z <= 3.2f;

        public void SavePosition()
        {
            if (!IsFocused) PlayerPrefs.SetString(layoutKey, JsonUtility.ToJson(position));
        }

        public void Reset()
        {
            position = home;
            SetFocused(false);
            PlayerPrefs.DeleteKey(layoutKey);
        }

        public void SetFocused(bool focused)
        {
            IsFocused = focused;
            if (focused) pose.SetLocalPositionAndRotation(new Vector3(0, 1.5f, 1.68f), Quaternion.identity);
            else pose.SetLocalPositionAndRotation(position, rotation);
        }

        public void SetVisible(bool visible)
        {
            frame.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
            var collider = pose.GetComponent<Collider>();
            if (collider != null) collider.enabled = visible;
        }
    }
}
