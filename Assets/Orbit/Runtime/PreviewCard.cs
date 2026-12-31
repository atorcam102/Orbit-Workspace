using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // A draggable stand-in for a printed image. It has its own collider and never
    // starts a device camera. The device and the preview use the same vertical offset.
    internal sealed class PreviewCard : IDisposable
    {
        public const float Clearance = .115f;
        private readonly SpatialPanel panel;
        private readonly Transform surface;
        private readonly VisualElement card;
        private readonly Label caption;
        private readonly string code;
        private int pointer = -1;
        private readonly PanelDrag drag = new PanelDrag();
        private bool visible = true;

        public PreviewCard(SpatialPanel panel, string code, Func<string, string, string> t, Action save)
        {
            this.panel = panel;
            this.code = code;
            var go = new GameObject("Preview card " + code);
            go.SetActive(false);
            surface = go.transform;
            surface.SetParent(panel.Surface.parent, false);
            surface.localScale = Vector3.one * (100f / SpatialPanel.Density);
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = panel.Surface.GetComponent<UIDocument>().panelSettings;
            doc.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            doc.worldSpaceSize = new Vector2(313, 96);
            doc.pivotReferenceSize = PivotReferenceSize.Layout;
            doc.pivot = Pivot.Center;
            go.SetActive(true);
            var root = doc.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("Daily"));
            card = Ui.Box(root, "preview-card");
            card.AddToClassList("daily");
            var artwork = Ui.Box(card, "print");
            artwork.pickingMode = PickingMode.Ignore;
            artwork.style.backgroundImage = Resources.Load<Texture2D>("Tags/Orbit-" + code);
            var copy = Ui.Box(card, "card-copy");
            copy.pickingMode = PickingMode.Ignore;
            caption = Ui.Label(copy, "", "card-tag");
            Ui.Label(copy, "", "card-caption");
            Translate(t);

            card.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || pointer != -1) return;
                pointer = e.pointerId;
                drag.Begin(surface, e.localPosition, pointer);
                card.CapturePointer(pointer);
                card.AddToClassList("dragging");
            });
            card.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pointer != e.pointerId || !card.HasPointerCapture(pointer) || !visible) return;
                if (!drag.Delta(surface, e.localPosition, out var shift)) return;
                var pose = panel.RestingPose;
                pose.position = SpatialPanel.Constrain(pose.position + shift);
                MoveWithPanel(pose);
                panel.SetPlacement(pose);
            });
            card.RegisterCallback<PointerUpEvent>(e =>
            {
                if (pointer == e.pointerId) card.ReleasePointer(pointer);
            });
            card.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (pointer != e.pointerId) return;
                pointer = -1;
                card.RemoveFromClassList("dragging");
                save();
            });
        }

        public void Translate(Func<string, string, string> t)
        {
            caption.text = t("SIMULATION", "SIMULACIÓN") + "  ·  " + code;
            card.Q<Label>(className: "card-caption").text = t("Drag the card", "Mueve la tarjeta");
        }

        public void MoveWithPanel(Pose pose) => surface.SetLocalPositionAndRotation(
            pose.position - Vector3.up * (panel.HalfHeight + Clearance), pose.rotation);

        public void SetVisible(bool show)
        {
            if (show == visible) return;
            visible = show;
            card.style.visibility = show ? Visibility.Visible : Visibility.Hidden;
            var collider = surface.GetComponent<Collider>();
            if (collider != null) collider.enabled = show;
        }

        public void Dispose()
        {
            if (surface != null) UnityEngine.Object.Destroy(surface.gameObject);
        }
    }
}
