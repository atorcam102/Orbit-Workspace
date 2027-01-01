using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private VisualElement Page(string id, string title, Action goBack)
        {
            InterruptAudio();
            ClosePicker();
            EndSpotView();
            if (!modal && Device) launcher.FaceViewer(session.Camera.transform);
            modal = true;
            durationInput = null;
            back = goBack;
            for (int i = 0; i < BoardState.Slots; i++)
            {
                Panels[i].CloseOptions();
                Panels[i].SetVisible(false);
                placements[i]?.HidePreview();
            }
            BuildDock(desktop);
            launcher.SetVisible(true);
            launcher.InvalidateButtons();
            var head = launcher.Header;
            head.Clear();
            if (title == null)
            {
                head.Add(new OrbitIcon(Mark.Orbit));
                Ui.Label(head, "Orbit", "wordmark");
            }
            else
            {
                new Control(head, "go-back", Mark.Back, "", goBack, "round").tooltip = T("Back", "Volver");
                Ui.Label(head, title, "page-title");
            }
            launcher.Body.Clear();
            launcher.Body.name = id;
            return launcher.Body;
        }

        private void Home()
        {
            var body = Page("board-home", null, Any ? ShowCards : (Action)null);
            var head = launcher.Header;
            new Control(head, "spaces", Mark.Layers, T("Spaces", "Espacios"), () => SpaceList(spaces.active / 4));
            new Control(head, "find", Mark.Locate, T("Find", "Buscar"), () => FindItems());
            new Control(head, "board-language", Mark.None, T("ES", "EN"), () =>
            {
                session.State.spanish = !session.State.spanish;
                session.Save();
                RefreshSlots();
                Home();
            }, "language").tooltip = T("Español", "English");
            new Control(head, "board-settings", Mark.Sliders, "", Settings, "round").tooltip = T("Settings", "Ajustes");
            if (Any) new Control(head, "close-home", Mark.Close, "", ShowCards, "round").tooltip = T("Close", "Cerrar");

            bool full = state.FreeSlot < 0;
            bool limit = state.cards.Count >= BoardState.Capacity;
            Ui.Label(body, full ? T("Your three panels", "Tus tres paneles") :
                limit ? T("Your collection is full", "Tu colección está llena") :
                T("What will you create?", "¿Qué quieres crear?"), "board-title");
            if (spaces.active != 0)
            {
                var tag = head.Q<Label>(className: "wordmark");
                tag.text = SpaceName(spaces.active);
                tag.AddToClassList("space-name");
            }
            var tiles = Ui.Box(body, "choices");
            for (int i = 0; i < BoardState.Slots; i++)
            {
                var card = full ? state.At(i) : null;
                var kind = card?.kind ?? (CardKind)i;
                void Choose()
                {
                    if (card != null) { Actions(card); return; }
                    var fresh = new QuickCard {kind = kind};
                    if (kind == CardKind.Timer) Show(fresh);
                    else if (kind == CardKind.List) Item(fresh, 0);
                    else EditText(fresh);
                }
                var choice = Ui.Add(tiles, new Button(Choose)
                    {name = full ? "manage-" + i : "new-" + kind.ToString().ToLowerInvariant()}, "action");
                choice.AddToClassList("choice");
                choice.AddToClassList(kind.ToString());
                choice.Add(new BoardIllustration(kind));
                Ui.Label(choice, full ? Summary(card) : Name(kind), "choice-name");
                choice.SetEnabled(full || !limit);
            }
            if (full || limit)
                Ui.Label(body, full ? T("Choose one to put away and free a spot.", "Elige un panel para guardarlo y hacer sitio.") :
                    T("Delete a saved panel to create another.", "Elimina un panel guardado para crear otro."), "board-tip");
            else
                Ui.Label(body, Device
                    ? T("Pinch to move a panel. Let go to save its place.", "Mueve el panel con la pinza y suéltalo para guardar su sitio.")
                    : T("Drag a panel by its top bar. Orbit remembers its place.", "Arrastra un panel por la barra superior. Orbit recordará su sitio."), "board-tip");
            var bar = Ui.Box(body, "board-footer");
            int count = state.cards.FindAll(c => c.slot < 0).Count;
            if (count > 0)
                new Control(bar, "stored", Mark.Tray, T("Saved", "Guardados") + "  ·  " + count, () => Stored());
            new Control(bar, "widgets", Mark.Widgets, "Widgets", Widgets).SetEnabled(!limit);
            new Control(bar, "voice", Mark.Mic, T("Voice", "Voz"), () => VoiceStudio()).SetEnabled(!limit);
            new Control(bar, "open-routines", Mark.Library, T("Routines", "Rutinas"), openRoutines, "secondary");
        }

        private string Summary(QuickCard card)
        {
            if (!string.IsNullOrEmpty(card.text)) return card.text.Split('\n')[0];
            if (card.kind == CardKind.List && card.items.Count > 0) return card.items[0].text;
            if (card.kind != CardKind.Timer) return Name(card.kind);
            return Name(card.kind) + " · " + (card.clock.secondsPart == 0 ? card.clock.minutes + " min" :
                FormatTime(card.clock.DurationSeconds));
        }

        private void Settings()
        {
            var body = Page("board-settings", T("Settings", "Ajustes"), Home);
            var mode = new Control(launcher.Header, "ambient", ambient ? Mark.Moon : Mark.Sun,
                ambient ? T("Ambient on", "Ambiente activo") : T("Ambient off", "Ambiente inactivo"), ToggleAmbient);
            mode.EnableInClassList("selected", ambient);
            session.AddSettings(body, Settings);
            if (Any) new Control(body, "gather", Mark.Center, T("Gather all panels", "Reunir los paneles"), Gather, "wide");
            var hint = Ui.Box(body, "help");
            if (ambient)
            {
                hint.Add(new OrbitIcon(Mark.Moon));
                Ui.Label(hint, Device
                    ? T("Panels fold after 4 seconds. Turn toward a panel or point to reopen it.",
                        "Los paneles se recogen en 4 segundos. Gira la cabeza hacia uno o apunta para abrirlo.")
                    : T("Panels fold after 4 seconds. Hover over one or click to open it again.",
                        "Los paneles se recogen en 4 segundos. Pasa el ratón por encima o pulsa para abrirlos."), "help-text");
                return;
            }
            hint.Add(new OrbitIcon(Mark.Hand));
            Ui.Label(hint, Device
                ? T("Pinch and move a panel. Release to pin it. Pinch twice in empty space to gather your panels.",
                    "Mueve un panel con la pinza y suéltalo para fijarlo. Haz dos pinzas en el aire para reunirlos.")
                : T("Drag the top bar to move a panel. Scroll over it to change distance. Orbit saves the position on this PC.",
                    "Arrastra la barra superior para mover un panel. Usa la rueda sobre ella para acercarlo. Orbit guarda la posición en este PC."), "help-text");
        }

        private void Stored(int page = 0)
        {
            var saved = state.cards.FindAll(c => c.slot < 0);
            if (saved.Count == 0) { Home(); return; }
            var body = Page("board-saved", T("Saved panels", "Paneles guardados"), Home);
            int last = (saved.Count - 1) / 4;
            page = Mathf.Clamp(page, 0, last);
            bool full = state.FreeSlot < 0;
            if (full) Ui.Label(body, T("Choose a saved panel, then pick its place.", "Elige un panel y luego dónde colocarlo."), "board-tip");
            for (int i = page * 4; i < Mathf.Min(saved.Count, page * 4 + 4); ++i)
            {
                var card = saved[i];
                var row = Ui.Box(body, "saved-row");
                var show = new Control(row, "restore-" + i, Icon(card.kind), Summary(card), () =>
                {
                    if (state.FreeSlot < 0) ChooseSlot(card, page);
                    else Show(card);
                }, "saved-card");
                show.AddToClassList(card.kind.ToString());
                show.tooltip = Summary(card);
                new Control(row, "delete-" + i, Mark.Delete, "", () => Confirm(card, () => Stored(page)), "round");
            }
            if (last > 0) Pager(body, page, last, Stored);
        }

        private void ChooseSlot(QuickCard saved, int savedPage)
        {
            var body = Page("board-swap", T("Which panel should we put away?", "¿Qué panel guardamos?"),
                () => Stored(savedPage));
            var incoming = Ui.Box(body, "summary");
            incoming.AddToClassList(saved.kind.ToString());
            incoming.Add(new OrbitIcon(Icon(saved.kind)));
            Ui.Label(incoming, Summary(saved), "summary-title");
            bool available = false;
            for (int i = 0; i < BoardState.Slots; i++)
            {
                var outgoing = state.At(i);
                if (outgoing == null) continue;
                bool pinned = Panels[i].IsPinned || placements[i].Busy;
                var row = Ui.Box(body, "saved-row");
                var button = new Control(row, "swap-" + i, Icon(outgoing.kind), Summary(outgoing),
                    () => Exchange(outgoing, saved), "saved-card");
                button.SetEnabled(!pinned && outgoing.Storable);
                available |= button.enabledSelf;
                button.AddToClassList(outgoing.kind.ToString());
                string hint = pinned ? T("Pinned", "Fijado") :
                    !outgoing.Storable ? T("Timer active", "Reloj activo") : T("Swap", "Cambiar");
                Ui.Label(button, hint, "swap-status");
            }
            Ui.Label(body, available ? T("The other panel stays in Saved.", "El otro panel quedará en Guardados.") :
                T("Release a pin, pause a timer or dismiss its alert first.",
                    "Suelta un panel, pausa un reloj o acepta su aviso primero."), "board-tip");
        }

        private void Pager(VisualElement parent, int page, int last, Action<int> jump)
        {
            var row = Ui.Box(parent, "board-pager");
            new Control(row, "prev-page", Mark.Back, "", () => jump(page - 1), "round").SetEnabled(page > 0);
            Ui.Label(row, $"{page + 1} / {last + 1}", "page-count");
            new Control(row, "next-page", Mark.Forward, "", () => jump(page + 1), "round").SetEnabled(page < last);
        }

        private void Actions(QuickCard card)
        {
            int i = card.slot;
            var body = Page("board-actions", Name(card.kind), ShowCards);
            var panel = Panels[i];
            var cm = placements[i].RadiusCm;
            new Control(launcher.Header, "proximity", Mark.Bell, cm == 0 ? T("Remind me", "Avísame") :
                cm / 100 + " m", () => Proximity(card)).SetEnabled(!placements[i].Busy);
            var preview = Ui.Box(body, "summary");
            preview.AddToClassList(card.kind.ToString());
            preview.Add(new OrbitIcon(Icon(card.kind)));
            Ui.Label(preview, Summary(card), "summary-title");
            bool restart = card.kind == CardKind.List && card.Completed > 0;
            bool palette = card.kind == CardKind.Timer;
            var editRow = restart || palette ? Ui.Box(body, "pair") : body;
            new Control(editRow, "change-text", Mark.Edit, card.kind == CardKind.Note ?
                T("Edit note", "Editar nota") : T("Rename", "Cambiar nombre"), () => EditText(card), restart || palette ? null : "wide");
            if (palette)
                new Control(editRow, "timer-style", Mark.Clock, T("Appearance", "Aspecto"), () => TimerStyle(card));
            if (restart)
                new Control(editRow, "reuse-list", Mark.Reset, T("Uncheck all", "Desmarcar todo"),
                    () => RestartList(card));
            if (panel.IsPinned || placements[i].Busy)
            {
                Ui.Label(body, T("Release the panel before putting it away or deleting it.",
                    "Suelta el panel antes de guardarlo o eliminarlo."), "board-tip");
                new Control(body, "show-place", Mark.Pin, T("Placement", "Ubicación"), () =>
                {
                    ShowCards();
                    placements[i].OpenMenu();
                }, "wide");
                return;
            }
            if (card.Storable)
                new Control(body, "put-away", Mark.Tray, T("Put away for later", "Guardar para después"),
                    () => Remove(card, false), "wide");
            else Ui.Label(body, T("Pause or dismiss the timer to put it away.",
                "Pausa el temporizador o acepta el aviso para guardarlo."), "board-tip");
            new Control(body, "delete-panel", Mark.Delete, T("Delete", "Eliminar"), () => Confirm(card, () => Actions(card)), "wide");
        }

        private void Confirm(QuickCard card, Action cancel)
        {
            var body = Page("board-delete", T("Delete panel?", "¿Eliminar el panel?"), cancel);
            Ui.Label(body, Summary(card), "delete-title");
            Ui.Label(body, card.clock.Running ? T("This will also stop the timer.", "También se detendrá el temporizador.") :
                !string.IsNullOrEmpty(card.media) ? T("This deletes the local copy, too.", "Se eliminará también la copia local.") :
                T("This cannot be undone.", "No podrás recuperarlo."), "board-tip");
            var row = Ui.Box(body, "pair");
            new Control(row, "cancel", Mark.None, T("Cancel", "Cancelar"), cancel);
            new Control(row, "confirm-delete", Mark.Delete, T("Delete", "Eliminar"), () => Remove(card, true), "danger");
        }
    }
}
