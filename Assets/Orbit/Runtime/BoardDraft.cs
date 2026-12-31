using System;
using Orbit.Core;
using UnityEngine;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private const string DraftKey = "Orbit.BoardDraft.v1";
        private bool firstVisit = true;

        // Only one editor can be open at a time. Never attach text from a
        // previous session to a different card, row or board revision.
        [Serializable]
        private sealed class Draft
        {
            public CardKind kind;
            public int slot, revision, space;
            public int row;
            public string initial;
            public string text;
            public bool append;
        }

        private static void ClearDraft()
        {
            if (!PlayerPrefs.HasKey(DraftKey)) return;
            PlayerPrefs.DeleteKey(DraftKey);
            PlayerPrefs.Save();
        }

        private bool ResumeDraft()
        {
            if (!PlayerPrefs.HasKey(DraftKey)) return false;
            Draft draft = null;
            try { draft = JsonUtility.FromJson<Draft>(PlayerPrefs.GetString(DraftKey)); }
            catch (ArgumentException) { }
            if (draft != null && ResumeDraft(draft)) return true;
            ClearDraft();
            return false;
        }

        private bool ResumeDraft(Draft draft)
        {
            if (draft.space != spaces.active || draft.revision != state.revision || draft.initial == null || string.IsNullOrWhiteSpace(draft.text) ||
                draft.text == draft.initial || draft.text.IndexOfAny(new[] {'\n', '\r', '\t'}) >= 0)
                return false;

            var card = state.At(draft.slot);
            if (draft.slot == -1)
            {
                if (state.FreeSlot < 0 || state.cards.Count >= BoardState.Capacity ||
                    (draft.kind != CardKind.Note && draft.kind != CardKind.List)) return false;
                card = new QuickCard {kind = draft.kind};
            }
            if (card == null || card.kind != draft.kind) return false;

            if (draft.row == -1)
            {
                int limit = card.kind == CardKind.Note ? QuickCard.NoteLength : QuickCard.TitleLength;
                if (draft.initial != card.text || draft.text.Length > limit ||
                    (card.slot == -1 && card.kind != CardKind.Note)) return false;
                EditText(card, draft.text);
            }
            else
            {
                if (card.kind != CardKind.List || draft.row < 0 || draft.row > card.items.Count ||
                    draft.row >= QuickCard.ItemLimit || draft.text.Length > QuickCard.ItemLength ||
                    draft.append != (draft.row == card.items.Count) ||
                    draft.initial != (draft.append ? "" : card.items[draft.row].text)) return false;
                Item(card, draft.row, draft.text);
            }
            return true;
        }
    }
}
