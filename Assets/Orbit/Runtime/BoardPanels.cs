using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private const int Rows = 4;
        private static string FormatTime(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

        private void Draw(int i)
        {
            var card = state.At(i);
            var panel = Panels[i];
            var head = panel.Header;
            var body = panel.Body;
            panel.Unfold();
            panel.InvalidateButtons();
            clocks[i] = null;
            daily[i] = null;
            if (card?.kind != CardKind.Calendar) monthOffset[i] = 0;
            head.Clear();
            body.Clear();
            if (photos[i] != null) UnityEngine.Object.Destroy(photos[i]);
            photos[i] = null;
            body.RemoveFromClassList("elapsed");
            if (card == null) return;
            foreach (CardKind kind in Enum.GetValues(typeof(CardKind)))
                head.parent.EnableInClassList(kind.ToString(), kind == card.kind);
            Ui.Box(head, "handle").pickingMode = PickingMode.Ignore;
            head.Add(new OrbitIcon(Icon(card.kind)));
            var name = Ui.Label(head, card.kind == CardKind.Note || card.text.Length == 0 ?
                Name(card.kind) : card.text, "panel-title");
            name.tooltip = name.text;
            placements[i].InstallPin();
            new Control(head, "actions", Mark.More, "", () => Actions(card), "round").tooltip =
                T("Edit or put away", "Editar o guardar");
            new Control(head, "create", state.FreeSlot >= 0 ? Mark.Plus : Mark.Orbit, "", Home, "round").tooltip =
                T("Open Orbit", "Abrir Orbit");
            switch (card.kind)
            {
                case CardKind.Note: Note(body, card); break;
                case CardKind.List: Checklist(body, card); break;
                case CardKind.Timer: Timer(body, card); break;
                case CardKind.Voice: VoicePanel(body, card); break;
                case CardKind.Time: WallClock(body, card); break;
                case CardKind.Calendar: CalendarPanel(body, card); break;
                case CardKind.Habit: Habit(body, card); break;
                case CardKind.Photo: PhotoPanel(body, card); break;
            }
        }

        private void Note(VisualElement body, QuickCard card)
        {
            var sheet = Ui.Box(body, "paper");
            var text = Ui.Label(sheet, card.text, "note-text");
            text.name = "note-text";
            int size = card.text.Length;
            text.style.fontSize = size <= 30 ? 47 : size <= 54 ? 37 : size <= 88 ? 30 : 24;
            Ui.Box(sheet, "fold");
            new Control(body, "edit-note", Mark.Edit, T("Edit note", "Editar nota"), () => EditText(card), "note-edit");
        }

        private void Checklist(VisualElement body, QuickCard card)
        {
            int slot = card.slot;
            int count = card.items.Count;
            int done = card.Completed;
            int last = Math.Max(0, (count - 1) / Rows);
            int page = pages[slot] = Math.Min(pages[slot], last);
            var progress = Ui.Box(body, "list-progress");
            Ui.Box(Ui.Box(progress, "progress-track"), "progress-amount").style.width =
                Length.Percent(count == 0 ? 0 : 100f * done / count);
            Ui.Label(progress, count > 0 && done == count ? T("All done", "Todo listo") : $"{done} / {count}", "list-count");
            if (count == 0) Ui.Label(body, T("Add your first item", "Añade el primer elemento"), "empty-list");
            for (int i = page * Rows; i < Math.Min(count, page * Rows + Rows); i++)
            {
                int index = i;
                var item = card.items[i];
                var row = Ui.Box(body, "check-row");
                var toggle = Ui.Add(row, new Button(() =>
                {
                    item.done = !item.done;
                    Save();
                    Draw(slot);
                }) {name = "item-" + index}, "action");
                toggle.AddToClassList("item");
                toggle.EnableInClassList("checked", item.done);
                var tick = Ui.Box(toggle, "tick");
                tick.pickingMode = PickingMode.Ignore;
                if (item.done) tick.Add(new OrbitIcon(Mark.Check));
                var label = Ui.Label(toggle, item.text, "item-text");
                if (item.text.Length > 20) label.AddToClassList("long");
                new Control(row, "edit-item-" + index, Mark.Edit, "", () => Item(card, index), "round").tooltip =
                    T("Edit item", "Editar elemento");
            }
            var bottom = Ui.Box(body, "list-bottom");
            if (count > 0 && done == count)
            {
                new Control(bottom, "reuse-list", Mark.Reset, last > 0 ? T("Reuse", "Repetir") :
                    T("Use again", "Repetir lista"), () => RestartList(card), "primary");
                if (count < QuickCard.ItemLimit)
                    new Control(bottom, "add-item", Mark.Plus, "", () => Item(card, count), "round").tooltip =
                        T("Add item", "Añadir elemento");
            }
            else
            {
                var add = new Control(bottom, "add-item", Mark.Plus, last > 0 ? T("Add", "Añadir") :
                    T("Add item", "Añadir elemento"), () => Item(card, count), "primary");
                add.SetEnabled(count < QuickCard.ItemLimit);
            }
            if (last > 0) Pager(bottom, page, last, target => { pages[slot] = target; Draw(slot); });
        }

        private void Timer(VisualElement body, QuickCard card)
        {
            int slot = card.slot;
            var timer = card.clock;
            var dial = new Dial(card.palette == 1 ? 0 : card.palette == 2 ? 2 : 1);
            body.EnableInClassList("dial-mint", card.palette == 1);
            body.EnableInClassList("dial-coral", card.palette == 2);
            body.Add(dial);
            var digits = Ui.Label(dial, "", "digits");
            var status = Ui.Label(dial, "", "clock-status");
            var durationButton = Ui.Add(dial, new Button(() => EditDuration(card))
                {name = "set-duration", tooltip = T("Set minutes and seconds", "Ajustar minutos y segundos")}, "action");
            durationButton.AddToClassList("dial-edit");
            var adjust = Ui.Box(body, "adjust");
            var minus = new Control(adjust, "minus", Mark.Minus, "1 min",
                () => Change(() => timer.ResetSeconds(timer.DurationSeconds - 60)));
            var choices = Ui.Box(adjust, "timer-presets");
            foreach (int duration in new[] { 5, 10, 25 })
            {
                new Control(choices, "duration-" + duration, Mark.None, duration.ToString(),
                    () => Change(() => timer.Reset(duration))).tooltip = duration + " min";
            }
            var plus = new Control(adjust, "plus", Mark.Plus, "1 min", () => Change(() => timer.AddMinuteAt(Now)));
            var row = Ui.Box(body, "row");
            var reset = new Control(row, "reset", Mark.Reset, "", () => Change(timer.Dismiss), "round")
                { tooltip = T("Reset", "Reiniciar") };
            var toggle = new Control(row, "toggle", Mark.Play, "", () => Change(() => timer.ToggleAt(Now)), "primary");

            void Change(Action change)
            {
                change();
                Save();
                UpdateClocks(Now);
            }

            void Render(long now)
            {
                int seconds = timer.SecondsAt(now);
                bool ended = seconds == 0;
                dial.UpdateTime(seconds, timer.DurationSeconds);
                digits.text = FormatTime(seconds);
                status.text = ended ? T("TIME'S UP", "TERMINADO") : timer.Running ? T("RUNNING", "EN MARCHA") :
                    timer.paused ? T("PAUSED", "EN PAUSA") : T("SET TIME", "AJUSTAR");
                body.EnableInClassList("elapsed", ended);
                if (ended) toggle.Set(Mark.Check, T("Dismiss", "Aceptar"));
                else if (timer.Running) toggle.Set(Mark.Pause, T("Pause", "Pausa"));
                else toggle.Set(Mark.Play, timer.paused ? T("Resume", "Seguir") : T("Start", "Iniciar"));
                minus.SetEnabled(timer.DurationSeconds > 60);
                durationButton.style.display = minus.style.display = choices.style.display =
                    timer.Ready ? DisplayStyle.Flex : DisplayStyle.None;
                plus.SetEnabled(timer.minutes < Countdown.Limit);
                reset.SetEnabled(!timer.Ready);
            }
            clocks[slot] = Render;
            Render(Now);
        }
    }
}
