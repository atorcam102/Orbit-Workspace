using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal enum CardTracking { Starting, PermissionNeeded, Unavailable, Ready }

    // Null on desktop. The preview never treats a window position as a physical anchor.
    internal interface IRoomTracking : IDisposable
    {
        void Tick(bool needsCards);
        Task<Guid> SaveAsync(Pose pose);
        Task<bool> ForgetAsync(Guid id);
        bool TryLocate(Guid id, out Pose pose);
        void RequestCards();
        CardTracking Cards { get; }
        bool TryFindCard(int index, out Vector3 point);
    }

    internal sealed class PanelPlacement : IDisposable
    {
        [Serializable]
        private sealed class Record
        {
            public bool card;
            public string id;
            public Vector3 preview;
            public bool automatic;
            public int radiusCm;
            public Pose offset = Pose.identity;
            // Relative to the user's upright view, never passed to the PICO anchor API.
            public Pose nearby;
        }

        private readonly SpatialPanel panel;
        private readonly IRoomTracking room;
        private readonly int index;
        private readonly Transform eye;
        private readonly string key;
        private readonly Func<string, string, string> t;
        private readonly Action leaveFocus;
        private Record record;
        private Control pin;
        private PreviewCard preview;
        private Guid anchor;
        private bool located, resolvedThisSession, busy, disposed;
        private bool linking, failedRemoval;
        private CardTracking lastStatus;
        private string error;
        private float retryAt;
        private bool Device => room != null;
        internal bool Busy => busy;
        internal bool Located => record != null && located && !busy;
        internal int RadiusCm => record?.radiusCm ?? 0;

        internal void RemindAt(int cm)
        {
            if (busy || (cm != 0 && cm != 100 && cm != 200 && cm != 300)) return;
            if (record == null)
            {
                if (cm != 0) SavePin(false, cm);
                return;
            }
            record.radiusCm = cm;
            Persist();
            RefreshPin();
        }
        private bool WaitingForRoom => Device && record != null && !UsesCard && !resolvedThisSession;
        internal bool UsesCard => record != null && record.card;
        internal string Code => index == 0 ? "A" : index == 1 ? "O" : "B";

        public PanelPlacement(SpatialPanel panel, int index, IRoomTracking room, Transform eye,
            Func<string, string, string> translate, Action leaveFocus, bool quick = false, bool newSlot = false, string scope = "")
        {
            this.panel = panel;
            this.index = index;
            this.room = room;
            this.eye = eye;
            this.leaveFocus = leaveFocus;
            t = translate;
            key = (quick ? "Orbit.BoardPlace.v1." : "Orbit.Place.v1.") + (Device ? "pico." : "desktop.") + index + scope;
            if (quick && Device)
            {
                panel.HandCanMove = () => !busy && (record == null ||
                    (record.automatic && !UsesCard && (located || WaitingForRoom) && !panel.IsGathered));
                panel.HandDrop = RememberDrop;
            }
            // A new card must never inherit an orphaned room pin. This can
            // happen if both copies of the board were damaged but pins survived.
            if (newSlot)
            {
                if (PlayerPrefs.HasKey(key))
                    PlayerPrefs.SetString(key + ".unreadable", PlayerPrefs.GetString(key));
                return;
            }
            panel.SetCompact(PlayerPrefs.GetString(key + ".size") == "small");
            if (!PlayerPrefs.HasKey(key)) return;
            try
            {
                var value = JsonUtility.FromJson<Record>(PlayerPrefs.GetString(key));
                if (value == null) return;
                if (Device && !value.card && (!Guid.TryParse(value.id, out anchor) || anchor == Guid.Empty)) return;
                if (!Device && SpatialPanel.Constrain(value.preview) != value.preview) return;
                if (value.radiusCm != 100 && value.radiusCm != 200 && value.radiusCm != 300) value.radiusCm = 0;
                if (value.automatic && !RoomSpace.Valid(value.offset)) value.offset = Pose.identity;
                Attach(value, true);
            }
            catch (ArgumentException) { Debug.LogWarning("Invalid panel placement. Using the movable layout."); }
        }

        internal void InstallPin()
        {
            pin = new Control(panel.Header, "placement", Mark.Pin, "", OpenMenu, "round");
            panel.InvalidateButtons();
            RefreshPin();
        }

        internal void OpenMenu()
        {
            failedRemoval = false;
            error = null;
            Menu();
        }

        internal void RefreshPin()
        {
            if (pin == null) return;
            pin.Set(RadiusCm > 0 ? Mark.Bell : UsesCard ? Mark.Card : Mark.Pin, "");
            pin.EnableInClassList("placed", record != null && located && !panel.IsGathered);
            pin.EnableInClassList("waiting", busy || (record != null && (!located || panel.IsGathered)));
            pin.tooltip = record == null ? t("Place this panel", "Colocar panel")
                : panel.IsGathered ? t("Return to saved place", "Volver al sitio guardado")
                : WaitingForRoom ? t("Approximate position", "Posición aproximada")
                : !located ? t("Looking for reference", "Buscando referencia")
                : t("Change placement", "Cambiar ubicación");
            preview?.Translate(t);
        }

        // Older saves have no preview. Reject positions behind the viewer or out of reach.
        private static bool UsablePreview(Pose at)
        {
            var p = at.position;
            return RoomSpace.Valid(at) && p.z > .5f && p.sqrMagnitude >= .56f && p.sqrMagnitude <= 20.26f &&
                Mathf.Abs(p.x) <= p.z * 1.2f && Mathf.Abs(p.y) <= p.z;
        }

        private void Attach(Record value, bool restoring = false)
        {
            record = value;
            resolvedThisSession = false;
            var at = panel.RestingPose;
            if (!Device) at.position = value.preview;
            else if (restoring && !value.card && UsablePreview(value.nearby))
                at = value.nearby.GetTransformedBy(PanelSpacing.View(eye));
            panel.SetPlacement(at);
            located = !Device;
            if (value.card && !Device)
            {
                preview = new PreviewCard(panel, eye.GetComponent<Camera>(), Code, t, SavePreview);
                preview.MoveWithPanel(at);
                record.preview = panel.RestingPose.position;
            }
            retryAt = 0;
            RefreshPin();
        }

        private void SavePreview()
        {
            if (Device || record == null) return;
            record.preview = panel.RestingPose.position;
            Persist();
        }

        private void Persist()
        {
            if (record == null) PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, JsonUtility.ToJson(record));
            PlayerPrefs.Save();
        }

        internal void HidePreview() => preview?.SetVisible(false);

        internal void Tick()
        {
            if (record == null || busy || panel.AdjustingPin) return;
            if (!Device)
            {
                preview?.SetVisible(panel.IsVisible && !panel.IsFocused && !panel.IsGathered && !panel.HasOptions);
                return;
            }
            if (!UsesCard && Time.unscaledTime < retryAt) return;
            bool found;
            bool statusChanged = false;
            Pose at = panel.RestingPose;
            if (UsesCard)
            {
                var status = room.Cards;
                statusChanged = status != lastStatus;
                lastStatus = status;
                found = room.TryFindCard(index, out var point);
                if (found)
                {
                    var forward = Vector3.ProjectOnPlane(point - eye.localPosition, Vector3.up);
                    if (forward.sqrMagnitude > .001f) at.rotation = Quaternion.LookRotation(forward);
                    at.position = point + Vector3.up * (panel.HalfHeight + PreviewCard.Clearance);
                }
            }
            else
            {
                found = room.TryLocate(anchor, out at);
                if (found && record.automatic) at = record.offset.GetTransformedBy(at);
                retryAt = Time.unscaledTime + (found ? .12f : .45f);
            }
            if (found)
            {
                resolvedThisSession = true;
                panel.SetPlacement(at);
            }
            if (located == found && !statusChanged) return;
            located = found;
            RefreshPin();
            if (found && linking)
            {
                linking = false;
                panel.CloseOptions();
            }
            else if (panel.HasOptions) Menu();
        }

        private void RememberDrop()
        {
            if (record == null) { SavePin(true); return; }
            if (!record.automatic || UsesCard || busy) return;

            // Reuse the local anchor on a second grab. A matching pose in its coordinate
            // system is enough to remember the new spot, with no extra device records.
            var target = new Pose(panel.Surface.localPosition, panel.Surface.localRotation);
            var nearby = RoomSpace.ToTracking(target, PanelSpacing.View(eye));
            if (WaitingForRoom)
            {
                // A provisional move must not overwrite the UUID or the physical offset.
                if (!UsablePreview(nearby)) return;
                record.nearby = nearby;
                panel.SetPlacement(target);
                Persist();
                return;
            }
            if (!room.TryLocate(anchor, out var reference) || !RoomSpace.Valid(reference))
            {
                located = false;
                error = t("Tracking was lost. The previous place is safe.",
                    "Se perdió el seguimiento. El lugar anterior sigue guardado.");
                RefreshPin();
                Menu();
                return;
            }
            var offset = RoomSpace.ToTracking(target, reference);
            if (!RoomSpace.Valid(offset)) return;
            record.offset = offset;
            record.nearby = nearby;
            panel.SetPlacement(target);
            Persist();
        }

        private async void SavePin(bool automatic, int radiusCm = 0)
        {
            if (busy || record != null) return;
            busy = true;
            error = null;
            Menu();
            var pose = panel.RestingPose;
            var nearby = Device ? RoomSpace.ToTracking(pose, PanelSpacing.View(eye)) : default;
            try
            {
                if (Device)
                {
                    anchor = await room.SaveAsync(pose);
                    if (anchor == Guid.Empty) throw new InvalidOperationException();
                }
                var location = new Record
                {
                    automatic = automatic,
                    radiusCm = radiusCm,
                    id = Device ? anchor.ToString("N") : "",
                    nearby = nearby,
                    preview = Device ? Vector3.zero : pose.position
                };
                if (disposed) record = location;
                else Attach(location);
                Persist();
                if (disposed) return;
                located = resolvedThisSession = true;
                panel.CloseOptions();
            }
            catch (Exception)
            {
                error = t("Could not save this place. Check tracking and retry.", "No se pudo fijar. Comprueba el seguimiento y vuelve a intentarlo.");
            }
            finally { EndOperation(); }
        }

        private void Link()
        {
            if (busy || record != null) return;
            error = null;
            Attach(new Record { card = true, preview = Device ? Vector3.zero : panel.RestingPose.position });
            Persist();
            leaveFocus();
            if (Device) StartTracking();
            else panel.CloseOptions();
        }

        private void StartTracking()
        {
            linking = true;
            room.RequestCards();
            Menu();
        }

        private async void Unpin()
        {
            if (busy || record == null) return;
            busy = true;
            error = null;
            Menu();
            try
            {
                if (Device && !UsesCard && !await room.ForgetAsync(anchor))
                    throw new InvalidOperationException();
                ForgetLink();
            }
            catch (Exception)
            {
                failedRemoval = true;
                error = t("Retry in the original room. Forgetting the link frees this panel but leaves the PICO anchor.",
                    "Reintenta en la sala original. Olvidar el vínculo libera el panel y conserva el anclaje en PICO.");
            }
            finally { EndOperation(); }
        }

        private void ForgetLink()
        {
            record = null;
            linking = located = false;
            Persist();
            if (disposed) return;
            preview?.Dispose();
            preview = null;
            anchor = Guid.Empty;
            leaveFocus();
            panel.ReleasePlacement();
            panel.CloseOptions();
            RefreshPin();
        }

        private void EndOperation()
        {
            busy = false;
            if (disposed) return;
            RefreshPin();
            if (panel.HasOptions) Menu();
        }

        private string Description()
        {
            if (busy) return t("Updating the anchor…", "Actualizando el anclaje…");
            if (error != null) return error;
            if (record == null)
                return Device ? t("Move the panel with a pinch. Pin it to the room or follow printed card ",
                    "Mueve el panel con la pinza. Fíjalo al lugar o sigue la tarjeta impresa ") + Code + "."
                    : t("Drag the header, then pin the panel. You can also try a moving card on this PC.",
                        "Arrastra la barra y fija el panel. También puedes probar una tarjeta móvil en este PC.");
            if (panel.IsGathered) return t("Your saved place is intact. Return there or release this panel.",
                "Tu sitio sigue guardado. Vuelve a él o suelta el panel.");
            if (WaitingForRoom)
                return record.automatic
                    ? t("Approximate position. Move it with a pinch. Your saved place returns when PICO finds it.",
                        "Posición aproximada. Muévelo con la pinza. Volverá a su sitio cuando PICO lo encuentre.")
                    : t("Approximate position. This panel will return to its saved place when PICO finds it.",
                        "Posición aproximada. El panel volverá a su sitio cuando PICO lo encuentre.");
            if (record.automatic && located)
                return t("Saved here. Pinch and move again to change its place.",
                    "Guardado aquí. Vuelve a moverlo con la pinza para cambiarlo de sitio.");
            if (!UsesCard)
                return !Device ? t("Pinned in this desktop layout. Release to move it.", "Fijado en este escritorio. Suéltalo para moverlo.")
                    : located ? t("Saved in this room on this headset.", "Lugar guardado en estas gafas.")
                    : t("Looking for the saved place. Move near it.", "Buscando el lugar guardado. Acércate a él.");
            if (!Device) return t("Simulation. Drag card ", "Simulación. Arrastra la tarjeta ") + Code +
                t(" below this panel.", " situada debajo de este panel.");
            switch (room.Cards)
            {
                case CardTracking.PermissionNeeded:
                    return t("To follow a card, allow spatial data in PICO settings and retry.",
                        "Para seguir la tarjeta, permite el acceso a datos espaciales en PICO y reintenta.");
                case CardTracking.Unavailable:
                    return t("Card tracking is unavailable. Retry or release the panel to move it by hand.",
                        "No hay seguimiento de tarjetas. Reintenta o suelta el panel para moverlo a mano.");
                case CardTracking.Starting:
                    return t("Waiting for headset tracking and permission…", "Esperando seguimiento y permiso de las gafas…");
            }
            return (located ? t("Following printed card ", "Siguiendo la tarjeta impresa ")
                : t("Show the headset printed card ", "Muestra a las gafas la tarjeta impresa ")) + Code + ".";
        }

        private void Menu()
        {
            var root = panel.OpenOptions();
            var head = Ui.Box(root, "place-top");
            Ui.Label(head, t("Placement", "Ubicación"), "page-title");
            new Control(head, "resize", Mark.None,
                panel.Compact ? t("Enlarge", "Ampliar") : t("Shrink", "Reducir"), Resize, "size-toggle")
                { tooltip = panel.Compact ? t("Full size", "Tamaño normal") : t("Make smaller", "Reducir tamaño") };
            new Control(head, "place-close", Mark.Close, "", panel.CloseOptions, "round");
            var content = Ui.Box(root, "place-info");
            content.Add(new OrbitIcon(UsesCard ? Mark.Card : Mark.Pin));
            Ui.Label(content, Description(), "place-description");
            if (busy) return;
            if (record == null)
            {
                new Control(root, "pin-here", Mark.Pin, t("Pin here", "Fijar aquí"), () => SavePin(false), "accent");
                new Control(root, "link-card", Mark.Card, (Device ? t("Follow card ", "Seguir tarjeta ")
                    : t("Simulate card ", "Simular tarjeta ")) + Code, Link);
                return;
            }
            if (Device && !UsesCard && failedRemoval && error != null)
                new Control(root, "forget-link", Mark.Close, t("Forget link only", "Olvidar vínculo"), ForgetLink);
            else if (panel.IsGathered)
                new Control(root, "place-return", Mark.Pin, t("Return to place", "Volver al sitio"), () =>
                {
                    leaveFocus();
                    panel.ReturnToPlacement();
                    panel.CloseOptions();
                    RefreshPin();
                }, "accent");
            else if (UsesCard && Device &&
                (room.Cards == CardTracking.Unavailable || room.Cards == CardTracking.PermissionNeeded))
                new Control(root, "retry-card", Mark.Card, t("Retry tracking", "Reintentar"), StartTracking);
            new Control(root, "unpin", Mark.Close, t("Release panel", "Soltar panel"), Unpin);
        }

        internal void ResetSlot()
        {
            if (busy || record != null) throw new InvalidOperationException("Release a place before clearing its slot.");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(key + ".size");
            panel.SetCompact(false);
            panel.Reset();
        }

        private void Resize()
        {
            SetSize(!panel.Compact);
            PlayerPrefs.Save();
            Menu();
        }

        internal void SetSize(bool compact)
        {
            float previous = panel.HalfHeight;
            panel.SetCompact(compact);
            if (panel.Compact) PlayerPrefs.SetString(key + ".size", "small");
            else PlayerPrefs.DeleteKey(key + ".size");
            if (preview != null)
            {
                var pose = panel.RestingPose;
                pose.position += Vector3.up * (panel.HalfHeight - previous);
                preview.MoveWithPanel(pose);
                SavePreview();
            }
        }

        public void Dispose()
        {
            disposed = true;
            panel.HandDrop = null;
            panel.HandCanMove = null;
            preview?.Dispose();
        }
    }
}
