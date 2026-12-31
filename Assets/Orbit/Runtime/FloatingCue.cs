using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // A read-only surface. It never steals input from the board behind it.
    internal sealed class FloatingCue : IDisposable
    {
        private readonly Camera camera;
        private readonly Transform surface;
        private readonly Label caption;
        private readonly OrbitIcon symbol;
        private float until;

        internal FloatingCue(Camera camera, PanelSettings settings, string name, Mark icon)
        {
            this.camera = camera;
            var go = new GameObject(name);
            go.SetActive(false);
            surface = go.transform;
            surface.SetParent(camera.transform.parent, false);
            surface.localScale = Vector3.one * .1f;
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            doc.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            doc.worldSpaceSize = new Vector2(770, 90);
            doc.pivotReferenceSize = PivotReferenceSize.Layout;
            doc.pivot = Pivot.Center;
            go.SetActive(true);
            SpatialPanel.SyncCollider(surface, false);
            var root = doc.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.styleSheets.Add(Resources.Load<StyleSheet>("Daily"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("Board"));
            var box = Ui.Box(root, "near-notice");
            box.pickingMode = PickingMode.Ignore;
            symbol = new OrbitIcon(icon);
            box.Add(symbol);
            caption = Ui.Label(box, "", "near-message");
            caption.name = "cue-text";
            Hide();
        }

        public void Show(string message, float seconds = 4, float rotation = 0)
        {
            if (caption.text != message) caption.text = message;
            symbol.style.rotate = new Rotate(new Angle(rotation));
            until = Time.unscaledTime + seconds;
            caption.parent.style.display = DisplayStyle.Flex;
        }

        public void Tick(float offset = -.285f)
        {
            if (until == 0) return;
            if (Time.unscaledTime >= until) { Hide(); return; }
            var eye = camera.transform;
            surface.SetPositionAndRotation(eye.TransformPoint(new Vector3(0, offset, 1) * 1.12f), eye.rotation);
        }

        internal void At(Vector3 localPoint, string name)
        {
            var eye = camera.transform;
            var point = eye.parent.TransformPoint(localPoint);
            var toward = point - eye.position;
            if (Vector3.Dot(toward, eye.forward) < .15f) { Hide(); return; }
            Show(name);
            float scale = Mathf.Clamp(toward.magnitude * .058f, .022f, .19f);
            surface.localScale = Vector3.one * scale;
            surface.SetPositionAndRotation(point, eye.rotation);
        }

        public void Hide()
        {
            until = 0;
            caption.parent.style.display = DisplayStyle.None;
        }

        public void Dispose()
        {
            if (surface != null) UnityEngine.Object.Destroy(surface.gameObject);
        }
    }
}
