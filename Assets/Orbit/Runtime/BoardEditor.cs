using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private void EditText(QuickCard card, string resume = null)
        {
            bool fresh = card.slot < 0;
            bool note = card.kind == CardKind.Note;
            Compose(card, -1, resume, fresh ? T("New note", "Nueva nota") : note ? T("Edit note", "Editar nota") :
                    T("Name", "Nombre") + " · " + Name(card.kind),
                card.text, note ? T("Write a reminder…", "Escribe un recordatorio…") : Name(card.kind),
                note ? QuickCard.NoteLength : QuickCard.TitleLength, !note, fresh ? Home : (Action)ShowCards,
                text =>
                {
                    if (!card.SetText(text)) return;
                    if (fresh) Show(card);
                    else Commit(card);
                });
        }

        private void Item(QuickCard card, int index, string resume = null)
        {
            bool first = card.slot < 0;
            bool append = index == card.items.Count;
            string initial = append ? "" : card.items[index].text;
            void Accept(string value)
            {
                if (!card.SetItem(index, value)) return;
                if (first) Show(card);
                else
                {
                    pages[card.slot] = index / Rows;
                    Commit(card);
                }
            }
            void Another(string value)
            {
                Accept(value);
                if (card.slot >= 0) Item(card, card.items.Count);
            }
            void Delete()
            {
                var body = Page("delete-row", T("Remove item?", "¿Eliminar el elemento?"), () => Item(card, index));
                Ui.Label(body, initial, "delete-title");
                var row = Ui.Box(body, "pair");
                new Control(row, "cancel", Mark.None, T("Cancel", "Cancelar"), () => Item(card, index));
                new Control(row, "remove-row", Mark.Delete, T("Delete", "Eliminar"), () =>
                {
                    card.items.RemoveAt(index);
                    Commit(card);
                }, "danger");
            }
            Compose(card, index, resume, first ? T("New list", "Nueva lista") : append ? T("Add item", "Añadir elemento") :
                    T("Edit item", "Editar elemento"), initial,
                first ? T("First item…", "Primer elemento…") : T("Item…", "Elemento…"),
                QuickCard.ItemLength, false, first ? Home : (Action)ShowCards, Accept,
                append && index + 1 < QuickCard.ItemLimit ? Another : (Action<string>)null,
                append ? null : (Action)Delete, first);
        }

        private void Commit(QuickCard card)
        {
            Save();
            Draw(card.slot);
            ShowCards();
        }

        private void ShortName(string title, string hint, string initial, Action cancel, Action<string> accept)
        {
            Compose(new QuickCard(), -1, null, title, initial, hint, QuickCard.TitleLength, false,
                cancel, text => accept(text.Trim()), saveDraft: false);
        }

        private void Compose(QuickCard card, int row, string resume, string title,
            string initial, string hint, int limit, bool allowEmpty,
            Action cancel, Action<string> accept, Action<string> another = null, Action remove = null,
            bool offerLists = false, bool saveDraft = true)
        {
            string value = resume ?? initial;
            if (resume != null) title = T("Recovered draft", "Borrador recuperado");
            bool keyboard = Device;
            var draft = new Draft
            {
                kind = card.kind, slot = card.slot, space = spaces.active, revision = state.revision, row = row, initial = initial,
                append = row >= 0 && row == card.items.Count
            };
            IVisualElementScheduledItem flush = null;
            void Finish(Action action)
            {
                flush?.Pause();
                if (saveDraft) ClearDraft();
                action();
            }
            Render();

            void Render()
            {
                var body = Page("write", title, () => Finish(cancel));
                var head = launcher.Header;
                Control templates = null;
                if (offerLists)
                    templates = new Control(head, "list-templates", Mark.None, T("Templates", "Plantillas"),
                        () => ListTemplates(Render));
                if (remove != null)
                    new Control(head, "delete-item", Mark.Delete, "", () => Finish(remove), "round").tooltip = T("Delete item", "Eliminar elemento");
                if (!Device)
                    new Control(head, "board-keys", Mark.Keyboard, "", () => { keyboard = !keyboard; Render(); }, "round")
                        .EnableInClassList("selected", keyboard);
                Control next = null;
                if (another != null)
                    next = new Control(head, "another-item", Mark.Plus, T("Another", "Otro"), () => Finish(() => another(value)));
                var ok = new Control(head, "save-text", Mark.Check, T("Done", "Listo"), () => Finish(() => accept(value)), "accent");
                var area = Ui.Box(body, "write-area");
                area.EnableInClassList("compact-input", keyboard);
                var count = Ui.Label(area, "", "character-count");
                void Changed(string text)
                {
                    if (text != value)
                    {
                        value = text;
                        if (saveDraft)
                        {
                            flush?.Pause();
                            if (text == initial || string.IsNullOrWhiteSpace(text)) ClearDraft();
                            else
                            {
                                draft.text = value;
                                PlayerPrefs.SetString(DraftKey, JsonUtility.ToJson(draft));
                                // Focus loss and app pause also flush PlayerPrefs.
                                flush = body.schedule.Execute(PlayerPrefs.Save).StartingIn(600);
                            }
                        }
                    }
                    if (templates != null) templates.style.display = text.Length == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    count.text = value.Length + " / " + limit;
                    bool allowed = allowEmpty || !string.IsNullOrWhiteSpace(value);
                    ok.SetEnabled(allowed);
                    next?.SetEnabled(allowed);
                }
                Changed(value);
                if (keyboard)
                {
                    var line = Ui.Label(area, "", "written");
                    void Typed(string text)
                    {
                        Changed(text);
                        line.EnableInClassList("placeholder", text.Length == 0);
                        line.EnableInClassList("dense", text.Length > 60);
                        line.text = text.Length == 0 ? hint : text + "│";
                    }
                    Typed(value);
                    PanelKeyboard.Add(launcher, value, limit, T("Space", "Espacio"), Typed);
                    return;
                }
                var field = Ui.Add(area, new TextField
                {
                    name = "board-input",
                    multiline = limit == QuickCard.NoteLength,
                    maxLength = limit,
                    value = value
                }, "write-field");
                field.textEdition.placeholder = hint;
                field.RegisterValueChangedCallback(e =>
                {
                    string line = e.newValue.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
                    if (line != e.newValue) field.SetValueWithoutNotify(line);
                    Changed(line);
                });
                field.RegisterCallback<KeyDownEvent>(e =>
                {
                    if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                    e.StopPropagation();
                    if (ok.enabledInHierarchy && field.panel != null) Finish(() => accept(value));
                }, TrickleDown.TrickleDown);
                field.schedule.Execute(() => { field.Focus(); field.SelectRange(value.Length, value.Length); });
                var help = Ui.Box(body, "edit-help");
                help.Add(new OrbitIcon(Mark.Keyboard));
                Ui.Label(help, T("Enter to save  ·  Esc to go back", "Intro para guardar  ·  Esc para volver"), "board-tip");
            }
        }
    }
}
