using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // A brief, non-interactive notification. It never replaces an editor,
    // moves a user's panel or takes a pinch intended for the workspace.
    internal sealed class TimerNotice
    {
        private readonly Camera camera;
        private readonly Transform surface;
        private readonly VisualElement banner;
        private readonly Label caption;
        private IVisualElementScheduledItem hide;
        private float previous = -10;
        private int count;

        public TimerNotice(Camera camera, PanelSettings settings)
        {
            this.camera = camera;
            var go = new GameObject("Timer notice");
            go.SetActive(false);
            surface = go.transform;
            surface.SetParent(camera.transform.parent, false);
            surface.localScale = Vector3.one * .1f;
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = new Vector2(620, 78);
            document.pivotReferenceSize = PivotReferenceSize.Layout;
            document.pivot = Pivot.Center;
            go.SetActive(true);
            SpatialPanel.SyncCollider(surface, false);
            var root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            root.styleSheets.Add(Resources.Load<StyleSheet>("Board"));
            root.styleSheets.Add(Resources.Load<StyleSheet>("Daily"));
            banner = Ui.Box(root, "timer-notice");
            banner.pickingMode = PickingMode.Ignore;
            banner.style.display = DisplayStyle.None;
            banner.Add(new OrbitIcon(Mark.Clock));
            caption = Ui.Label(banner, "", "notice-message");
            caption.name = "timer-message";
        }

        // Two clocks can expire in the same frame. Give one sound and a total.
        public bool Show(string title, bool spanish)
        {
            bool first = Time.unscaledTime - previous > .8f;
            previous = Time.unscaledTime;
            count = first ? 1 : count + 1;
            caption.text = first
                ? (spanish ? "Tiempo cumplido  ·  " : "Time’s up  ·  ") + title
                : count + (spanish ? " temporizadores terminados" : " timers finished");
            // Place once in the current field of view. The notice stays in the
            // room when a person turns to find the timer.
            const float distance = 1.15f;
            // The narrowest desktop view has a 0.448 half-height at unit
            // distance. Keep the whole strip visible across window resizes.
            const float offset = .37f;
            var pose = camera.transform;
            surface.SetPositionAndRotation(pose.TransformPoint(new Vector3(0, offset, 1) * distance), pose.rotation);
            banner.style.display = DisplayStyle.Flex;
            hide?.Pause();
            hide = banner.schedule.Execute(() => banner.style.display = DisplayStyle.None).StartingIn(5500);
            return first;
        }
    }
}
