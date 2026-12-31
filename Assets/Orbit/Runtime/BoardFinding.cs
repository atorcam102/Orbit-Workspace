using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private string PlaceKey => Device ? "Orbit.Places.pico.v1" : "Orbit.Places.desktop.v1";
        private PlaceBook book;
        private PlaceBook Book => book ??= LocalSnapshot.Read<PlaceBook>(PlaceKey, b => b.Valid(Device)) ?? new PlaceBook();
        private bool disposed, locatingBusy;
        private Action spotTick;
        private FloatingCue targetLabel;

        private void FindItems(int page = 0)
        {
            if (Book.items.Count == 0) { NewMark(); return; }
            var body = Page("places", T("Where did I leave it?", "¿Dónde lo dejé?"), Home);
            new Control(launcher.Header, "add-mark", Mark.Plus, T("Mark", "Marcar"), NewMark)
                .SetEnabled(Book.items.Count < PlaceBook.Limit);
            Ui.Label(body, T("Choose an item to find the point you saved.", "Elige un objeto para volver al punto guardado."), "board-tip");
            int last = (Book.items.Count - 1) / 3;
            page = Mathf.Clamp(page, 0, last);
            for (int i = page * 3; i < Mathf.Min(Book.items.Count, page * 3 + 3); i++)
            {
                var place = Book.items[i];
                var row = Ui.Box(body, "saved-row");
                new Control(row, "guide-" + i, Mark.Locate, place.name, () => Guide(place, page), "saved-card");
                new Control(row, "move-mark-" + i, Mark.Pin, T("Move", "Mover"), () => MarkPoint(place.name, place));
                new Control(row, "forget-mark-" + i, Mark.Delete, "", () => DeletePoint(place, page), "round")
                    .tooltip = T("Delete mark", "Borrar marca");
            }
            if (last > 0) Pager(body, page, last, FindItems);
        }

        private void NewMark()
        {
            Action cancel = Book.items.Count == 0 ? Home : () => FindItems();
            var body = Page("new-mark", T("Mark an item", "Marcar un objeto"), cancel);
            var hero = Ui.Box(body, "near-hero");
            hero.Add(new OrbitIcon(Mark.Locate));
            Ui.Label(hero, T("What are you leaving here?", "¿Qué dejas aquí?"), "near-title");
            Ui.Label(body, T("Orbit remembers a point. If you move the item, update the mark.",
                "Orbit recuerda un punto. Si cambias el objeto de sitio, mueve la marca."), "near-description");
            var row = Ui.Box(body, "pair");
            Add("keys", T("Keys", "Llaves"));
            Add("wallet", T("Wallet", "Cartera"));
            Add("bag", T("Bag", "Mochila"));
            new Control(body, "custom-mark", Mark.Edit, T("Another item", "Otro objeto"),
                () => ShortName(T("Name the item", "Nombre del objeto"), T("Glasses…", "Gafas…"), "",
                    NewMark, Choose), "wide");

            void Add(string id, string label) =>
                new Control(row, "mark-" + id, Mark.None, label, () => Choose(label));

            void Choose(string label)
            {
                var old = Book.items.Find(v => string.Equals(v.name, label, StringComparison.OrdinalIgnoreCase));
                MarkPoint(label, old);
            }
        }

        private void MarkPoint(string title, SavedPlace previous)
        {
            Action cancel = previous == null ? NewMark : () => FindItems();
            var body = Page("mark-point", title, cancel);
            var eye = session.Camera.transform;
            launcher.ShowMarker(eye, Device);
            var hint = Ui.Label(body, Device ? T("Pinch and move this target", "Mueve el punto con la pinza") :
                T("Drag the top bar to position", "Arrastra la barra de arriba"), "mark-tip");
            var pointer = Ui.Box(body, "mark-row");
            new Control(pointer, "mark-nearer", Mark.Minus, "", () => launcher.ShiftMarker(eye, -.25f), "round");
            pointer.Add(new OrbitIcon(Mark.Locate));
            new Control(pointer, "mark-further", Mark.Plus, "", () => launcher.ShiftMarker(eye, .25f), "round");
            var label = Ui.Label(body, "", "mark-distance");
            new Control(body, "save-mark", Mark.Pin, previous == null ?
                T("Save this point", "Guardar este punto") : T("Move mark here", "Mover marca aquí"), SavePoint, "accent");
            spotTick = () =>
            {
                float distance = Vector3.Distance(launcher.Surface.localPosition, eye.localPosition);
                if (!locatingBusy) label.text = distance.ToString("0.0") + " m";
            };

            async void SavePoint()
            {
                if (locatingBusy) return;
                SetSpotBusy(true, cancel);
                label.text = T("Saving…", "Guardando…");
                var target = new Pose(launcher.Surface.localPosition, launcher.Surface.localRotation);
                var added = await SavedPlace.Save(session.Room, title, target);
                if (disposed) return;
                SetSpotBusy(false, cancel);
                if (added == null)
                {
                    hint.text = T("Check tracking, then retry.", "Comprueba el seguimiento y reintenta.");
                    return;
                }
                if (previous != null) Book.items.Remove(previous);
                Book.items.Insert(0, added);
                LocalSnapshot.Write(PlaceKey, Book);
                Guide(added, 0);
                if (previous != null && !await previous.Forget(session.Room) && !disposed)
                    Debug.LogWarning("The new marker is saved. The old device anchor could not be removed.");
            }
        }

        private void SetSpotBusy(bool busy, Action cancel)
        {
            locatingBusy = busy;
            back = busy ? null : cancel;
            launcher.HandCanMove = busy ? () => false : null;
            launcher.Header.SetEnabled(!busy);
            launcher.Body.SetEnabled(!busy);
        }

        private void Guide(SavedPlace place, int page)
        {
            Action done = () => FindItems(page);
            var body = Page("guide-point", place.name, done);
            var eye = session.Camera.transform;
            var direction = new OrbitIcon(Mark.Arrow);
            launcher.Header.Add(direction);
            var measure = Ui.Label(launcher.Header, "", "guide-range");
            var line = Ui.Label(body, "", "guide-detail");
            line.name = "guide-description";
            targetLabel ??= new FloatingCue(session.Camera, session.Spatial, "Saved point", Mark.Locate);
            float nextLookup = 0;
            Vector3 point = default;
            bool available = false;
            int lastDecimeters = -1;
            spotTick = () =>
            {
                launcher.FollowView(eye);
                if (Time.unscaledTime >= nextLookup)
                {
                    available = place.Locate(session.Room, out point);
                    nextLookup = Time.unscaledTime + (available ? .12f : .45f);
                }
                if (!available)
                {
                    direction.Set(Mark.Locate);
                    direction.style.rotate = new Rotate(new Angle(0));
                    measure.text = "—";
                    lastDecimeters = -1;
                    line.text = T("Looking for the saved place…", "Buscando el lugar guardado…");
                    targetLabel.Hide();
                    return;
                }
                Vector3 delta = Quaternion.Inverse(eye.localRotation) * (point - eye.localPosition);
                var bearing = new Bearing(delta.x, delta.y, delta.z);
                bool onTarget = bearing.Arrived || bearing.Centered;
                direction.Set(onTarget ? Mark.Locate : Mark.Arrow);
                direction.style.rotate = new Rotate(new Angle(onTarget ? 0 : bearing.Degrees));
                int decimeters = Mathf.RoundToInt(bearing.Meters * 10);
                if (decimeters != lastDecimeters)
                {
                    lastDecimeters = decimeters;
                    measure.text = bearing.Meters.ToString("0.0") + " m";
                }
                line.text = bearing.Arrived ? T("You are at the saved point", "Estás en el punto guardado") :
                    bearing.Behind ? T("Turn toward the arrow", "Gira hacia la flecha") :
                    bearing.Centered ? T("Straight ahead", "Justo enfrente") : T("Look toward the arrow", "Mira hacia la flecha");
                targetLabel.At(point, place.name);
            };
            spotTick();
        }

        private void DeletePoint(SavedPlace place, int page)
        {
            Action cancel = () => FindItems(page);
            var body = Page("remove-point", T("Delete mark?", "¿Borrar la marca?"), cancel);
            Ui.Label(body, place.name, "delete-title");
            var info = Ui.Label(body, T("This removes the saved point.", "Se eliminará el punto guardado."), "board-tip");
            var row = Ui.Box(body, "pair");
            new Control(row, "cancel-mark", Mark.None, T("Cancel", "Cancelar"), cancel);
            bool localOnly = false;
            Control remove = null;
            remove = new Control(row, "delete-mark", Mark.Delete, T("Delete", "Eliminar"), async () =>
            {
                if (locatingBusy) return;
                SetSpotBusy(true, cancel);
                bool success = localOnly || await place.Forget(session.Room);
                if (disposed) return;
                SetSpotBusy(false, cancel);
                if (!success)
                {
                    localOnly = true;
                    info.text = T("PICO could not remove this anchor. You can forget the link in Orbit only.",
                        "PICO no ha podido borrar el anclaje. Puedes quitar solo el vínculo de Orbit.");
                    remove.Set(Mark.Delete, T("Forget link", "Quitar vínculo"));
                    return;
                }
                Book.items.Remove(place);
                LocalSnapshot.Write(PlaceKey, Book);
                FindItems(page);
            }, "danger");
        }

        private void TickSpot() => spotTick?.Invoke();

        private void EndSpotView()
        {
            if (spotTick == null) return;
            spotTick = null;
            targetLabel?.Hide();
            launcher.EndSpecialView(session.Camera.transform);
        }
    }
}
