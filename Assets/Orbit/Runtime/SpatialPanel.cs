using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Desktop drags use the screen bounds. Hand grabs use the viewer's current position.
    public sealed class SpatialPanel
    {
        public const float Density = 600f;
        private readonly Transform pose;
        public Transform Surface => pose;
        private readonly VisualElement frame;
        private readonly UIDocument document;
        private Control folded;
        private Label detail;
        private Vector2 fullSize;
        internal bool IsFolded => folded != null;
        internal bool HandOver { get; private set; }
        internal bool MouseOver { get; private set; }
        internal bool InUse => HasOptions || IsFocused || AdjustingPin || pointer != -1 || movingByHand;
        private bool movingByHand;
        private readonly Vector3 home;
        private readonly bool stationary;
        private bool marker, tray;
        internal bool IsMarker => marker;
        private Camera desktop;
        internal System.Action HandDrop { get; set; }
        internal System.Func<bool> HandCanMove { get; set; }
        internal bool AdjustingPin { get; private set; }
        private readonly Quaternion rotation;
        private Quaternion looseRotation;
        private readonly Vector2 halfSize;
        private readonly string baseKey;
        private string layoutKey;
        private Vector3 position;
        private Pose placement;
        private VisualElement options;
        public bool IsFocused { get; private set; }
        public bool IsVisible { get; private set; } = true;
        public bool IsPinned { get; private set; }
        public bool IsGathered { get; private set; }
        public bool CanMove => IsVisible && (!stationary || marker) && !IsFocused && options == null &&
            (HandCanMove?.Invoke() ?? !IsPinned);
        internal bool HasOptions => options != null;
        internal Pose RestingPose => IsPinned ? placement : new Pose(position, looseRotation);
        internal const float CompactScale = .62f;
        internal Vector2 HalfSize => (marker ? document.worldSpaceSize / (2 * Density) : halfSize) * (Compact ? CompactScale : 1f);
        // A gathered panel still owns an anchor. Its visible copy may be far from that anchor.
        internal Pose LayoutPose => FitLayout(IsPinned && !IsGathered ? placement :
            new Pose(position, looseRotation), HalfSize);
        internal float HalfHeight => HalfSize.y;
        internal bool Compact { get; private set; }
        private readonly PanelDrag drag = new PanelDrag();
        private int pointer = -1;
        public VisualElement Body { get; }

        public SpatialPanel(Transform parent, PanelSettings settings, StyleSheet style,
            string title, string icon, string badge, int side, string layout = "Panel")
        {
            stationary = layout == "Launcher";
            bool quick = layout == "Quick" || stationary;
            bool daily = layout == "Daily" || quick;
            home = new Vector3(side * (daily ? 1.045f : 0.99f), 1.5f, side == 0 ? 2f : daily ? 1.99f : 1.91f);
            rotation = Quaternion.Euler(0, side * (daily ? 24 : 20), 0);
            if (quick)
            {
                var lane = PanelSpacing.Lane(side);
                home = stationary ? new Vector3(0, 1.5f, 1.85f) : lane.position + Vector3.up * 1.5f;
                rotation = lane.rotation;
            }
            var go = new GameObject(title);
            go.SetActive(false);
            pose = go.transform;
            pose.SetParent(parent, false);
            // Runtime PanelSettings defaults to 100 pixels per unit and auto-fit colliders.
            pose.localScale = Vector3.one * (100f / Density);
            layoutKey = baseKey = $"Orbit.{layout}.v1.{side}";
            RestorePosition(quick && !stationary);

            document = go.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = daily
                ? (side == 0 ? new Vector2(752, 692) : new Vector2(420, 562))
                : (side == 0 ? new Vector2(684, 608) : new Vector2(456, 528));
            if (quick) document.worldSpaceSize = stationary ? new Vector2(888, 610) : new Vector2(536, 578);
            fullSize = document.worldSpaceSize;
            halfSize = fullSize / (2 * Density);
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
                if (quick)
                {
                    root.styleSheets.Add(Resources.Load<StyleSheet>("Board"));
                    frame.AddToClassList(stationary ? "launcher" : "quick");
                }
                else frame.AddToClassList(side == 0 ? "guide" : side < 0 ? "left-clock" : "right-clock");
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

            frame.RegisterCallback<PointerEnterEvent>(e => MouseOver = true);
            frame.RegisterCallback<PointerLeaveEvent>(e => MouseOver = false);
            header.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 || pointer != -1 || e.target is Button || !CanMove) return;
                pointer = e.pointerId;
                drag.Begin(pose, e.localPosition, pointer);
                header.CapturePointer(pointer);
                frame.AddToClassList("moving");
            });
            header.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!CanMove || pointer != e.pointerId || !header.HasPointerCapture(pointer)) return;
                if (drag.Delta(pose, e.localPosition, out var delta)) MoveTo(pose.localPosition + delta);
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
                if (!CanMove) return;
                MoveTo(pose.localPosition + Vector3.forward * Mathf.Sign(e.delta.y) * 0.09f);
                SavePosition();
                e.StopPropagation();
            });
        }

        private void RestorePosition(bool allowRotation)
        {
            Vector3 restored = home;
            looseRotation = rotation;
            if (PlayerPrefs.HasKey(layoutKey))
            {
                try
                {
                    var saved = JsonUtility.FromJson<SavedPosition>(PlayerPrefs.GetString(layoutKey));
                    restored = new Vector3(saved.x, saved.y, saved.z);
                    if (allowRotation && saved.oriented && IsValid(restored) && Mathf.Abs(saved.yaw) <= 180)
                        looseRotation = Quaternion.Euler(0, saved.yaw, 0);
                }
                catch (System.ArgumentException) { restored = home; }
            }
            pose.localRotation = looseRotation;
            MoveTo(!stationary && IsValid(restored) ? restored : home);
        }

        // Layout keys for the original board stay unchanged when adding spaces.
        internal void SelectLayout(string suffix, Transform eye)
        {
            Unfold();
            CloseOptions();
            IsPinned = IsGathered = IsFocused = AdjustingPin = false;
            layoutKey = baseKey + suffix;
            SetCompact(false);
            RestorePosition(true);
            if (eye != null && !PlayerPrefs.HasKey(layoutKey)) FaceViewer(eye);
        }

        public VisualElement Header { get; }
        public void InvalidateButtons() => buttons = null;
        private Vector2 PanelPoint(Vector3 hit)
        {
            var local = pose.InverseTransformPoint(hit);
            return frame.contentRect.center + new Vector2(local.x, -local.y) * 100f;
        }

        public Button ButtonAt(Vector3 hit)
        {
            if (!IsVisible) return null;
            var pixel = PanelPoint(hit);
            if (folded != null) return folded;
            buttons ??= (options ?? frame).Query<Button>(className: "action").ToList();
            foreach (var target in buttons)
                if (target.panel != null && target.resolvedStyle.display != DisplayStyle.None &&
                    target.visible && target.ContainsPoint(frame.ChangeCoordinatesTo(target, pixel)))
                    return target;
            return null;
        }

        private System.Collections.Generic.List<Button> buttons;

        // Keep the collider and the rendered surface the same height. A folded
        // reminder must not swallow a pinch meant for the panel behind it.
        internal void Fold(Mark icon, string title, string line, System.Action expand)
        {
            if (folded != null)
            {
                if (detail.text != line) detail.text = line;
                return;
            }
            if (InUse) return;
            Header.style.display = Body.style.display = DisplayStyle.None;
            document.worldSpaceSize = new Vector2(fullSize.x, 138);
            folded = new Control(frame, "expand", icon, "", expand, "folded");
            var words = Ui.Box(folded, "fold-text");
            words.pickingMode = PickingMode.Ignore;
            Ui.Label(words, title, "fold-title");
            detail = Ui.Label(words, line, "fold-detail");
            folded.Add(new OrbitIcon(Mark.Forward));
            InvalidateButtons();
        }

        internal void Unfold()
        {
            if (folded == null) return;
            folded.RemoveFromHierarchy();
            folded = null;
            detail = null;
            document.worldSpaceSize = fullSize;
            Header.style.display = Body.style.display = StyleKeyword.Null;
            InvalidateButtons();
        }

        internal VisualElement OpenOptions()
        {
            Unfold();
            CloseOptions();
            Header.style.display = Body.style.display = DisplayStyle.None;
            options = Ui.Box(frame, "placement");
            InvalidateButtons();
            return options;
        }

        internal void CloseOptions()
        {
            if (options == null) return;
            options.RemoveFromHierarchy();
            options = null;
            Header.style.display = Body.style.display = StyleKeyword.Null;
            InvalidateButtons();
        }

        private VisualElement cursor;

        public void SetHandFeedback(bool hover, bool grabbed, Vector3 hit = default, bool pressed = false)
        {
            HandOver = hover;
            movingByHand = grabbed;
            frame.EnableInClassList("aimed", hover);
            frame.EnableInClassList("moving", grabbed || pointer != -1);
            if (!IsVisible || !hover || grabbed)
            {
                if (cursor != null) cursor.style.display = DisplayStyle.None;
                return;
            }
            if (cursor == null)
            {
                cursor = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform };
                cursor.AddToClassList("pinch-cursor");
                frame.Add(cursor);
            }
            cursor.BringToFront();
            cursor.style.display = DisplayStyle.Flex;
            cursor.EnableInClassList("pressing", pressed);
            var point = PanelPoint(hit);
            cursor.style.translate = new Translate(point.x - 9, point.y - 9);
        }

        public void MoveTo(Vector3 point)
        {
            if (IsFocused || IsPinned || !(point.sqrMagnitude < 10000f)) return;
            position = desktop == null ? Constrain(point) :
                FitToScreen(desktop, new Pose(point, looseRotation), HalfSize);
            pose.localPosition = position;
        }

        internal void MoveByHand(Vector3 requested, Vector3 eyes)
        {
            if (!CanMove) return;
            var at = RoomSpace.InReach(requested, eyes, looseRotation);
            if (!RoomSpace.Valid(at)) return;
            AdjustingPin = IsPinned;
            // Treat a live drag as a preview until the hand opens deliberately.
            pose.SetLocalPositionAndRotation(at.position, at.rotation);
        }

        internal void FinishHandMove(Vector3 start, bool released)
        {
            bool adjusting = AdjustingPin;
            AdjustingPin = false;
            if (!released || !CanMove || Vector3.Distance(pose.localPosition, start) < .025f)
            {
                if (!IsFocused) Present();
                return;
            }
            if (!adjusting)
            {
                position = pose.localPosition;
                looseRotation = pose.localRotation;
            }
            if (HandDrop == null) SavePosition();
            else HandDrop.Invoke();
            if (adjusting) Present();
        }

        internal void FaceViewer(Transform eye)
        {
            // Menus and new cards open where the user is looking, even after walking away.
            var at = new Pose(home - Vector3.up * 1.5f, rotation).GetTransformedBy(PanelSpacing.View(eye));
            pose.SetLocalPositionAndRotation(at.position, at.rotation);
            position = at.position;
            looseRotation = at.rotation;
        }

        // Reuse the launcher collider for mark placement so the same pinch, drag and
        // depth controls work without occupying or moving a board slot.
        internal void ShowMarker(Transform eye, bool device)
        {
            FaceViewer(eye);
            marker = true;
            frame.AddToClassList("marker");
            document.worldSpaceSize = new Vector2(560, 330);
            desktop = device ? null : eye.GetComponent<Camera>();
        }

        internal void ShiftMarker(Transform eye, float change)
        {
            if (!marker) return;
            Vector3 delta = position - eye.localPosition;
            if (desktop != null) MoveTo(position + Vector3.forward * change);
            else
            {
                var bounded = RoomSpace.InReach(position + delta.normalized * change, eye.localPosition, looseRotation);
                position = bounded.position;
                looseRotation = bounded.rotation;
                Present();
            }
        }

        internal void FollowView(Transform eye)
        {
            if (!tray)
            {
                tray = true;
                frame.AddToClassList("guidance");
                document.worldSpaceSize = new Vector2(850, 187);
            }
            pose.SetPositionAndRotation(eye.TransformPoint(new Vector3(0, -.26f, 1) * 1.65f), eye.rotation);
        }

        internal void EndSpecialView(Transform eye)
        {
            if (!marker && !tray) return;
            marker = tray = false;
            desktop = null;
            frame.RemoveFromClassList("marker");
            frame.RemoveFromClassList("guidance");
            document.worldSpaceSize = fullSize;
            FaceViewer(eye);
        }

        internal void PlaceNew(Pose relative, Pose view)
        {
            var at = relative.GetTransformedBy(view);
            position = at.position;
            looseRotation = at.rotation;
            Present();
            // The initial arrangement is relative to the viewer until the user
            // moves the card and the headset can save a real room anchor.
            var start = relative.position + Vector3.up * 1.5f;
            if (start != home) StorePosition(start, relative.rotation);
        }

        internal void SetDesktop(Camera camera)
        {
            desktop = camera;
            if (!IsFocused) Present();
        }

        // Fit real panel corners, including the near edge of a rotated surface.
        internal static Vector3 FitToScreen(Camera camera, Pose at, Vector2 half, float extraBottom = 0)
        {
            var right = at.rotation * Vector3.right * half.x;
            float nearEdge = Mathf.Abs(right.z);
            float slope = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float below = half.y + extraBottom;
            // 2% top/side margins and 12.5% at the bottom for the 99/900-unit dock.
            const float top = .96f, bottom = .75f;
            var point = SpatialPanel.Constrain(at.position);
            point.z = Mathf.Max(point.z, nearEdge + (half.y + below) / ((top + bottom) * slope));
            float height = (point.z - nearEdge) * slope;
            float width = Mathf.Max(0, height * camera.aspect * top - Mathf.Abs(right.x));
            point.x = Mathf.Clamp(point.x, -width, width);
            float eyes = camera.transform.localPosition.y;
            point.y = Mathf.Clamp(point.y, eyes - height * bottom + below, eyes + height * top - half.y);
            return point;
        }

        internal Pose FitLayout(Pose at, Vector2 half)
        {
            if (desktop != null) at.position = FitToScreen(desktop, at, half);
            return at;
        }

        private void Present()
        {
            // Keep the original resting pose when a window resize temporarily reduces the usable area.
            var at = LayoutPose;
            pose.SetLocalPositionAndRotation(at.position, at.rotation);
        }

        internal void SetCompact(bool compact)
        {
            bool resize = compact != Compact;
            Compact = compact;
            pose.localScale = Vector3.one * (100f * (compact && !IsFocused ? CompactScale : 1f) / Density);
            if (resize && !IsFocused) Present();
        }

        internal static Vector3 Constrain(Vector3 point) => new Vector3(Mathf.Clamp(point.x, -1.65f, 1.65f),
            Mathf.Clamp(point.y, 0.9f, 2.1f), Mathf.Clamp(point.z, 1.38f, 3.2f));

        private static bool IsValid(Vector3 value) =>
            Mathf.Abs(value.x) <= 1.65f && value.y >= 0.9f && value.y <= 2.1f &&
            value.z >= 1.38f && value.z <= 3.2f;

        // Older versions stored a Vector3. Preserve those fields for old layouts.
        [System.Serializable]
        private struct SavedPosition
        {
            public float x, y, z, yaw;
            public bool oriented;
        }

        public void SavePosition()
        {
            if (!stationary && !IsFocused && !IsPinned) StorePosition(position, looseRotation);
        }

        private void StorePosition(Vector3 at, Quaternion facing)
        {
            if (!IsValid(at)) { PlayerPrefs.DeleteKey(layoutKey); return; }
            var saved = new SavedPosition
            {
                x = at.x, y = at.y, z = at.z,
                oriented = true, yaw = Mathf.DeltaAngle(0, facing.eulerAngles.y)
            };
            PlayerPrefs.SetString(layoutKey, JsonUtility.ToJson(saved));
        }

        // A room anchor is already in tracking space. Clamping it to desktop bounds
        // would move the panel away from its real position after the viewer walks.
        internal void SetPlacement(Pose location)
        {
            if (!RoomSpace.Valid(location)) return;
            placement = location;
            IsPinned = true;
            if (!IsFocused && !IsGathered) Present();
        }

        internal void ReleasePlacement()
        {
            if (!IsGathered)
            {
                position = placement.position;
                looseRotation = placement.rotation;
            }
            IsGathered = IsPinned = false;
            SetFocused(false);
            SavePosition();
        }

        internal void ReturnToPlacement()
        {
            IsGathered = false;
            SetFocused(false);
        }

        public void Reset(Transform eye = null)
        {
            CloseOptions();
            IsGathered = IsPinned;
            position = home;
            looseRotation = rotation;
            if (eye != null) FaceViewer(eye);
            SetFocused(false);
            PlayerPrefs.DeleteKey(layoutKey);
        }

        public void SetFocused(bool focused)
        {
            if (focused) Unfold();
            IsFocused = focused;
            SetCompact(Compact);
            if (focused) pose.SetLocalPositionAndRotation(new Vector3(0, 1.5f, 1.68f), Quaternion.identity);
            else Present();
        }

        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            if (!visible) { MouseOver = false; SetHandFeedback(false, false); }
            frame.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
            SyncCollider(pose, visible);
        }

        internal static void SyncCollider(Transform surface, bool visible)
        {
            // These runtime surfaces start on Default. Unity may add the auto-fit
            // collider *after* a surface is hidden. The layer gates both input paths
            // immediately, including any collider that gets generated later.
            surface.gameObject.layer = visible ? 0 : LayerMask.NameToLayer("Ignore Raycast");
            if (surface.TryGetComponent<Collider>(out var collider)) collider.enabled = visible;
        }
    }
}
