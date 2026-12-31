using System;
using System.Collections.Generic;

namespace Orbit.Core
{
    [Serializable]
    public sealed class DayMark
    {
        public int day;
        public string note = "";
    }

    // Local civil days, independent of DST, UTC offsets or the current UI language.
    public static class DayBook
    {
        public const int Limit = 366;
        private const int HabitLimit = 3660;
        public static int Day(DateTime value) => (int)(value.Date.Ticks / TimeSpan.TicksPerDay);

        public static bool Valid(QuickCard card)
        {
            if (card.alarm < 0 || card.alarm > 1440 || card.rangOn < 0 || card.rangOn > Day(DateTime.MaxValue))
                return false;
            if (card.kind != CardKind.Time && (card.alarm != 0 || card.rangOn != 0 || card.twelveHour)) return false;
            if (card.palette < 0 || card.palette > 2 || (card.kind != CardKind.Timer && card.palette != 0)) return false;
            var dates = card.dates;
            if (dates == null || dates.Count == 0) return true;
            bool habit = card.kind == CardKind.Habit;
            if ((!habit && card.kind != CardKind.Calendar) || dates.Count > (habit ? HabitLimit : Limit)) return false;
            int previous = -1;
            foreach (var mark in dates)
            {
                if (mark == null || mark.day <= previous || mark.day > Day(DateTime.MaxValue) ||
                    mark.note == null || mark.note.Length > QuickCard.ItemLength ||
                    (habit ? mark.note.Length != 0 : string.IsNullOrWhiteSpace(mark.note))) return false;
                previous = mark.day;
            }
            return true;
        }

        public static DayMark At(QuickCard card, DateTime value)
        {
            int key = Day(value);
            return card.dates?.Find(mark => mark.day == key);
        }

        public static bool SetPlan(QuickCard card, DateTime date, string value)
        {
            if (card.kind != CardKind.Calendar) return false;
            string note = (value ?? "").Trim();
            if (note.Length > QuickCard.ItemLength) return false;
            var mark = At(card, date);
            if (note.Length == 0) return mark != null && card.dates.Remove(mark);
            if (mark == null)
            {
                card.dates ??= new List<DayMark>();
                if (card.dates.Count >= Limit) return false;
                mark = new DayMark {day = Day(date)};
                Insert(card, mark);
            }
            mark.note = note;
            return true;
        }

        private static void Insert(QuickCard card, DayMark mark)
        {
            int index = card.dates.FindIndex(d => d.day > mark.day);
            card.dates.Insert(index < 0 ? card.dates.Count : index, mark);
        }

        public static void CheckIn(QuickCard card, DateTime today)
        {
            if (card.kind != CardKind.Habit) return;
            card.dates ??= new List<DayMark>();
            var existing = At(card, today);
            if (existing != null) card.dates.Remove(existing);
            else
            {
                if (card.dates.Count >= HabitLimit) card.dates.RemoveAt(0);
                Insert(card, new DayMark {day = Day(today)});
            }
        }

        // Yesterday's streak remains visible until today's chance to check in has passed.
        public static int Streak(QuickCard card, DateTime today)
        {
            int target = Day(today), count = 0;
            for (int i = (card.dates?.Count ?? 0) - 1; i >= 0; --i)
            {
                int value = card.dates[i].day;
                if (value > target) continue;
                if (count == 0 && value == target - 1) target--;
                if (value != target) break;
                --target;
                ++count;
            }
            return count;
        }

        // The alarm is a foreground reminder, not a system alarm. Zero is off, one is midnight.
        public static bool Ring(QuickCard card, DateTime now)
        {
            if (card.kind != CardKind.Time || card.slot < 0 || card.alarm == 0 ||
                card.alarm != now.Hour * 60 + now.Minute + 1 || card.rangOn == Day(now)) return false;
            card.rangOn = Day(now);
            return true;
        }
    }
}
