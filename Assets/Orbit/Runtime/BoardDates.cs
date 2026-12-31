using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private readonly int[] monthOffset = new int[BoardState.Slots];

        private void CalendarPanel(VisualElement body, QuickCard card)
        {
            int slot = card.slot;
            DateTime today = DateTime.Today;
            var first = new DateTime(today.Year, today.Month, 1).AddMonths(monthOffset[slot]);
            void Shift(int offset)
            {
                monthOffset[slot] = Mathf.Clamp(offset, -120, 120);
                Draw(slot);
            }
            var head = Ui.Box(body, "month");
            new Control(head, "earlier", Mark.Back, "", () => Shift(monthOffset[slot] - 1), "round")
                .SetEnabled(monthOffset[slot] > -120);
            new Control(head, "month", Mark.None, Month(first) + "  " + first.Year, () => Shift(0), "month-title")
                .tooltip = T("Back to this month", "Volver al mes actual");
            new Control(head, "later", Mark.Forward, "", () => Shift(monthOffset[slot] + 1), "round")
                .SetEnabled(monthOffset[slot] < 120);
            int start = ((int)first.DayOfWeek + 6) % 7;
            int length = DateTime.DaysInMonth(first.Year, first.Month);
            var legend = Ui.Box(body, "week");
            for (int i = 0; i < 7; ++i)
                Ui.Label(legend, Weekday(first.AddDays(i - start)), "weekday");
            for (int y = 0; y < 6; y++)
            {
                var week = Ui.Box(body, "week");
                for (int x = 0; x < 7; ++x)
                {
                    int number = y * 7 + x - start + 1;
                    if (number < 1 || number > length) { Ui.Box(week, "blank-day"); continue; }
                    var date = first.AddDays(number - 1);
                    var plan = DayBook.At(card, date);
                    var button = new Control(week, "day-" + number, Mark.None, number.ToString(),
                        () => Plan(card, date), "date");
                    button.EnableInClassList("today", date == today);
                    if (plan != null)
                    {
                        button.tooltip = plan.note;
                        Ui.Box(button, "entry-dot").pickingMode = PickingMode.Ignore;
                    }
                    else button.SetEnabled((card.dates?.Count ?? 0) < DayBook.Limit);
                }
            }
            var current = DayBook.At(card, today);
            var link = new Control(body, "today", Mark.Calendar,
                T("Today", "Hoy") + (current == null ? "" : "  ·  " + current.note),
                () => { if (monthOffset[slot] != 0) Shift(0); else Plan(card, today); }, "today-link");
            link.SetEnabled(monthOffset[slot] != 0 || current != null || (card.dates?.Count ?? 0) < DayBook.Limit);
        }

        private void Plan(QuickCard card, DateTime date)
        {
            var current = DayBook.At(card, date);
            void Update(string text)
            {
                if (DayBook.SetPlan(card, date, text)) Commit(card);
                else ShowCards();
            }
            Compose(card, -1, null, date.Day + " " + Month(date) + " " + date.Year,
                current?.note ?? "", T("Plan for the day…", "Plan del día…"),
                QuickCard.ItemLength, false, ShowCards, Update,
                remove: current != null ? () => Update("") : (Action)null, saveDraft: false);
        }

        private void Habit(VisualElement body, QuickCard card)
        {
            var today = DateTime.Today;
            bool done = DayBook.At(card, today) != null;
            int streak = DayBook.Streak(card, today);
            var box = Ui.Box(body, "habit-box");
            Ui.Label(box, T("CURRENT STREAK", "RACHA ACTUAL"), "habit-title");
            var meter = Ui.Box(box, "streak");
            Ui.Label(meter, streak.ToString(), "habit-count");
            Ui.Label(meter, streak == 1 ? T("day", "día") : T("days", "días"), "habit-unit");
            var week = Ui.Box(box, "week");
            for (int i = -6; i <= 0; i++)
            {
                DateTime date = today.AddDays(i);
                var cell = Ui.Box(week, "habit-day");
                bool hit = DayBook.At(card, date) != null;
                var circle = Ui.Box(cell, "check-dot");
                circle.EnableInClassList("done", hit);
                circle.EnableInClassList("current", i == 0);
                if (hit) circle.Add(new OrbitIcon(Mark.Check));
                Ui.Label(cell, Weekday(date), "weekday");
            }
            new Control(body, "habit-toggle", done ? Mark.Reset : Mark.Check,
                done ? T("Undo today", "Deshacer hoy") : T("Done today", "Hecho hoy"), () =>
                {
                    DayBook.CheckIn(card, DateTime.Today);
                    Save();
                    Draw(card.slot);
                }, done ? "secondary" : "primary");
        }
    }
}
