using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private void Widgets()
        {
            var body = Page("widgets-page", "Widgets", Home);
            void Tile(VisualElement row, CardKind kind, Action add)
            {
                var choice = Ui.Add(row, new Button(add) {name = "widget-" + kind.ToString().ToLowerInvariant()}, "action");
                choice.AddToClassList("choice");
                choice.AddToClassList(kind.ToString());
                choice.Add(new BoardIllustration(kind));
                Ui.Label(choice, Name(kind), "choice-name");
            }
            var top = Ui.Box(body, "choices");
            Tile(top, CardKind.Time, () => AddTool(new QuickCard {kind = CardKind.Time}));
            Tile(top, CardKind.Calendar, () => AddTool(new QuickCard {kind = CardKind.Calendar}));
            Tile(top, CardKind.Habit, () => ShortName(T("New habit", "Nuevo hábito"),
                T("Read for ten minutes", "Leer diez minutos"), "", Widgets,
                title => AddTool(new QuickCard {kind = CardKind.Habit, text = title})));
            var bottom = Ui.Box(body, "choices");
            Tile(bottom, CardKind.Photo, () => PhotoPage());
            Tile(bottom, CardKind.Voice, () => VoiceStudio());
            Tile(bottom, CardKind.Timer, () => AddTool(new QuickCard {kind = CardKind.Timer}));
            Ui.Label(body, state.FreeSlot >= 0 ? T("Pick a widget to place it here.", "Elige un widget para colocarlo aquí.") :
                T("Pick a widget, then choose a panel to put away.", "Elige un widget y después qué panel guardar."), "board-tip");
        }

        private void TimerStyle(QuickCard card)
        {
            var body = Page("timer-style", T("Appearance", "Aspecto"), () => Actions(card));
            var swatches = Ui.Box(body, "choices");
            int selected = card.palette, slot = card.slot;
            bool small = Panels[slot].Compact;
            var options = new Button[3];
            void Select(int id)
            {
                selected = id;
                for (int j = 0; j < options.Length; j++) options[j].EnableInClassList("picked", id == j);
            }
            for (int i = 0; i < options.Length; i++)
            {
                int id = i;
                var tile = Ui.Add(swatches, new Button(() => Select(id)) { name = "style-" + i }, "action");
                tile.AddToClassList("choice");
                var dial = new Dial(i == 1 ? 0 : i == 2 ? 2 : 1);
                dial.UpdateTime(45, 60);
                tile.Add(dial);
                Ui.Label(tile, i == 0 ? T("Lilac", "Lila") : i == 1 ? T("Mint", "Menta") : "Coral", "choice-name");
                options[i] = tile;
            }
            Select(selected);
            var sizes = Ui.Box(body, "pair");
            Control compact = null, large = null;
            compact = new Control(sizes, "small", Mark.Minus, T("Compact", "Compacto"), () => Size(true));
            large = new Control(sizes, "large", Mark.Plus, T("Full size", "Normal"), () => Size(false));
            void Size(bool value)
            {
                small = value;
                compact.EnableInClassList("selected", small);
                large.EnableInClassList("selected", !small);
            }
            Size(small);
            new Control(body, "save-style", Mark.Check, T("Apply", "Aplicar"), () =>
            {
                card.palette = selected;
                if (Panels[slot].Compact != small) placements[slot].SetSize(small);
                Commit(card);
            }, "primary").SetEnabled(!placements[slot].Busy);
        }

        private readonly Action<DateTime>[] daily = new Action<DateTime>[BoardState.Slots];
        private long nextDateCheck;
        private int currentDay = -1;
        private long lastAlarmCheck = -1;

        private void TickDates(long now)
        {
            if (now < nextDateCheck && now >= lastTick) return;
            nextDateCheck = now + 1000 - now % 1000;
            DateTime local = DateTime.Now;
            int day = DayBook.Day(local);
            bool midnight = currentDay != -1 && day != currentDay;
            currentDay = day;
            for (int i = 0; i < BoardState.Slots; ++i)
            {
                if (midnight && (state.At(i)?.kind == CardKind.Calendar || state.At(i)?.kind == CardKind.Habit))
                    Draw(i);
                daily[i]?.Invoke(local);
            }

            // Evaluate each placed clock once a minute, including other spaces.
            long minute = local.Ticks / TimeSpan.TicksPerMinute;
            if (lastAlarmCheck == minute) return;
            lastAlarmCheck = minute;
            for (int i = 0; i < spaces.records.Count; ++i)
            {
                var board = boards[i];
                if (board == null) continue;
                foreach (var card in board.cards)
                {
                    if (!DayBook.Ring(card, local)) continue;
                    LocalSnapshot.Write(Key + Scope(i), board);
                    string prefix = i == spaces.active ? "" : SpaceName(i) + " · ";
                    session.Notify(prefix + Summary(card) + " · " + local.ToString("HH:mm"));
                }
            }
        }

        private void WallClock(VisualElement body, QuickCard card)
        {
            var box = Ui.Box(body, "time-box");
            var date = Ui.Label(box, "", "day-name");
            var time = Ui.Label(box, "", "time-now");
            var track = Ui.Box(box, "second-track");
            var progress = Ui.Box(track, "second-progress");
            var period = Ui.Label(box, "", "period");
            period.style.display = card.twelveHour ? DisplayStyle.Flex : DisplayStyle.None;
            var row = Ui.Box(body, "pair");
            string label = card.alarm == 0 ? T("Set alarm", "Alarma") : FormatTime(card.alarm - 1);
            new Control(row, "set-alarm", Mark.Bell, label, () => EditDuration(card))
                .EnableInClassList("selected", card.alarm > 0);
            new Control(row, "time-format", Mark.None, card.twelveHour ? "24 h" : "12 h", () =>
            {
                card.twelveHour = !card.twelveHour;
                Save();
                Draw(card.slot);
            });
            long lastMinute = -1;
            void Render(DateTime now)
            {
                if (lastMinute != now.Ticks / TimeSpan.TicksPerMinute)
                {
                    date.text = Weekday(now) + "  ·  " + now.Day + " " + Month(now);
                    time.text = now.ToString(card.twelveHour ? "h:mm" : "HH:mm");
                    lastMinute = now.Ticks / TimeSpan.TicksPerMinute;
                }
                progress.style.width = Length.Percent((now.Second + 1) * (100f / 60));
                if (card.twelveHour) period.text = now.Hour < 12 ? "AM" : "PM";
            }
            daily[card.slot] = Render;
            Render(DateTime.Now);
        }

        private string Weekday(DateTime date) => (session.State.spanish ? SpanishWeek : EnglishWeek)[(int)date.DayOfWeek];
        private string Month(DateTime date) => (session.State.spanish ? SpanishMonths : EnglishMonths)[date.Month - 1];
        private static readonly string[] EnglishWeek = {"Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"};
        private static readonly string[] SpanishWeek = {"Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb"};
        private static readonly string[] EnglishMonths =
            {"January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"};
        private static readonly string[] SpanishMonths =
            {"enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"};
    }
}
