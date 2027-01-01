using System;
using System.Collections.Generic;

namespace Orbit.Core
{
    public enum CardKind { Note, List, Timer, Voice, Time, Calendar, Habit, Photo }

    [Serializable]
    public sealed class CheckItem
    {
        public string text;
        public bool done;
    }

    [Serializable]
    public sealed class QuickCard
    {
        public const int NoteLength = 140, TitleLength = 24, ItemLength = 36, ItemLimit = 32;
        public CardKind kind;
        // A visible slot owns its room placement. Stored cards have no physical link.
        public int slot = -1;
        public string text = "";
        public string media = "";
        public List<DayMark> dates;
        public int alarm, rangOn, palette;
        public bool twelveHour, crop;
        public List<CheckItem> items = new List<CheckItem>();
        public Countdown clock = new Countdown(5);

        public int Completed
        {
            get
            {
                int count = 0;
                foreach (var item in items) if (item.done) ++count;
                return count;
            }
        }
        public bool Storable => slot >= 0 && (kind != CardKind.Timer || !clock.Running);

        public bool SetText(string value)
        {
            value = Clean(value);
            if (kind == CardKind.Note ? value.Length == 0 || value.Length > NoteLength
                                      : value.Length > TitleLength) return false;
            text = value;
            return true;
        }

        // Passing Count appends. Editing a checked row preserves its state.
        public bool SetItem(int index, string value)
        {
            value = Clean(value);
            if (kind != CardKind.List || value.Length == 0 || value.Length > ItemLength ||
                index < 0 || index > items.Count || index >= ItemLimit) return false;
            if (index == items.Count) items.Add(new CheckItem());
            items[index].text = value;
            return true;
        }

        private static string Clean(string value) =>
            (value ?? "").Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').Trim();

        public bool Valid
        {
            get
            {
                if (kind < CardKind.Note || kind > CardKind.Photo || text == null ||
                    items == null || items.Count > ItemLimit || clock == null || !clock.Valid) return false;
                if (kind == CardKind.Note ? string.IsNullOrWhiteSpace(text) || text.Length > NoteLength
                                          : text.Length > TitleLength) return false;
                if (!DayBook.Valid(this)) return false;
                if (crop && kind != CardKind.Photo) return false;
                bool attached = kind == CardKind.Voice || kind == CardKind.Photo;
                if (attached ? !LocalMedia.ValidId(media) : !string.IsNullOrEmpty(media)) return false;
                if (kind != CardKind.List && items.Count != 0) return false;
                if (kind != CardKind.Timer && !clock.Ready) return false;
                return items.TrueForAll(item => item != null && !string.IsNullOrWhiteSpace(item.text) &&
                    item.text.Length <= ItemLength);
            }
        }
    }

    // Unity serializes this whole small board, independently of routines and their two clocks.
    [Serializable]
    public sealed class BoardState
    {
        public const int Slots = 3, Capacity = 48;
        public List<QuickCard> cards = new List<QuickCard>();
        public int revision;

        public QuickCard At(int slot) => slot >= 0 && slot < Slots ? cards.Find(c => c.slot == slot) : null;

        public int FreeSlot
        {
            get
            {
                if (At(1) == null) return 1;
                if (At(0) == null) return 0;
                return At(2) == null ? 2 : -1;
            }
        }

        public bool Show(QuickCard card)
        {
            int free = FreeSlot;
            if (free < 0 || card == null || card.slot != -1 || !card.Valid) return false;
            if (!cards.Contains(card))
            {
                if (cards.Count >= Capacity) return false;
                cards.Add(card);
            }
            card.slot = free;
            return true;
        }

        public bool Keep(QuickCard card)
        {
            if (card == null || !card.Valid || card.slot != -1 || card.clock.Running ||
                cards.Contains(card) || cards.Count >= Capacity) return false;
            cards.Insert(0, card);
            return true;
        }

        public bool Store(QuickCard card)
        {
            if (card == null || !card.Storable || !cards.Remove(card)) return false;
            card.slot = -1;
            cards.Insert(0, card);
            return true;
        }

        // Validate both ends before changing the board. No fourth slot is needed,
        // even at capacity, and an active countdown can never disappear in storage.
        public bool Exchange(QuickCard visible, QuickCard saved)
        {
            if (visible == null || !visible.Storable || At(visible.slot) != visible ||
                saved == null || saved.slot != -1 || !cards.Contains(saved) ||
                !saved.Valid || saved.clock.Running) return false;
            int slot = visible.slot;
            if (!Store(visible)) return false;
            saved.slot = slot;
            return true;
        }

        public bool Valid
        {
            get
            {
                if (cards == null || cards.Count > Capacity) return false;
                var occupied = new bool[Slots];
                foreach (var card in cards)
                {
                    if (card == null || !card.Valid || card.slot < -1 || card.slot >= Slots) return false;
                    if (card.slot == -1)
                    {
                        if (card.clock.Running) return false;
                        continue;
                    }
                    if (occupied[card.slot]) return false;
                    occupied[card.slot] = true;
                }
                return true;
            }
        }
    }
}
