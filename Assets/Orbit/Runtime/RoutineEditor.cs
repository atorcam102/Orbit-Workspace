using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class RoutineView
    {
        private Routine draft;
        private bool replacing, dirty;
        private int cursor;

        private void Edit(bool fromExisting, bool replace)
        {
            draft = fromExisting ? state.Active.Draft(state.spanish) :
                new Routine(Guid.NewGuid().ToString("N"), "", "", new RoutineStep(""));
            cursor = 0;
            replacing = replace;
            dirty = false;
            ShowEditor();
        }

        private void LeaveEditor()
        {
            draft = null;
            if (replacing) Checklist(0);
            else Library(state.selected / 4);
        }

        private void CancelEditor()
        {
            if (!dirty) { LeaveEditor(); return; }
            Confirm(T("Discard changes?", "¿Descartar cambios?"),
                T("Unsaved edits will be lost.", "Se perderán los cambios que no hayas guardado."),
                T("Discard", "Descartar"), LeaveEditor);
        }

        private void Confirm(string question, string detail, string confirm, Action accept)
        {
            Page("confirm", ShowEditor);
            Heading(T("My routines", "Mis rutinas"));
            var box = Ui.Box(body, "detail");
            Ui.Label(box, question, "instruction");
            Ui.Label(box, detail, "subtitle");
            var buttons = Ui.Box(body, "pair");
            new Control(buttons, "cancel", Mark.Back, T("Cancel", "Cancelar"), ShowEditor);
            new Control(buttons, "confirm", Mark.Delete, confirm, accept, "danger");
        }

        private void Finish()
        {
            draft.title = draft.title.Trim();
            foreach (var step in draft.steps) step.text = step.text.Trim();
            for (int i = 0; i < draft.steps.Length; i++)
                if (draft.steps[i].text.Length == 0) { cursor = i; break; }
            if (!draft.Valid)
            {
                ShowEditor(true);
                return;
            }
            if (state.Save(draft, replacing))
            {
                draft = null;
                ChangeGuide(() => { });
            }
        }

        private void ShowEditor() => ShowEditor(false);

        private void ShowEditor(bool error)
        {
            Page("editor-page", CancelEditor);
            Heading(replacing ? T("Edit routine", "Editar rutina") : T("New routine", "Nueva rutina"));
            new Control(header, "cover", Mark.Smiley, T("Cover", "Portada"), ChooseCover);
            if (replacing)
                new Control(header, "delete-list", Mark.Delete, "", () =>
                    Confirm(T("Delete this routine?", "¿Eliminar esta rutina?"), draft.title,
                        T("Delete", "Eliminar"), () =>
                        {
                            draft = null;
                            Change(state.RemoveActive);
                            Library(0);
                        }), "round").tooltip = T("Delete routine", "Eliminar rutina");
            new Control(header, "save", Mark.Check, T("Save", "Guardar"), Finish, "accent");

            var item = draft.steps[cursor];
            Ui.Label(body, error ? T("A name and every step are required.", "Escribe un nombre y completa cada paso.")
                : T("ROUTINE NAME", "NOMBRE DE LA RUTINA"), error ? "error" : "overline");
            Field(true, draft.title, T("e.g. Morning walk", "Ej. Paseo de la mañana"), v => draft.title = v);
            var position = Ui.Box(body, "position");
            Ui.Label(position, T("STEP ", "PASO ") + (cursor + 1) + " / " + draft.steps.Length, "overline");
            new Control(position, "prev-step", Mark.Back, "", () => { cursor--; ShowEditor(); }, "round").SetEnabled(cursor > 0);
            new Control(position, "next-step", Mark.Forward, "", () => { cursor++; ShowEditor(); }, "round")
                .SetEnabled(cursor + 1 < draft.steps.Length);
            Field(false, item.text, T("What do you need to do?", "¿Qué tienes que hacer?"), v => item.text = v);
            var duration = Ui.Box(body, "duration");
            duration.Add(new OrbitIcon(Mark.Clock));
            Ui.Label(duration, T("Timer", "Temporizador"), "item-title");
            new Control(duration, "shorter", Mark.Minus, "", () => Time(item.minutes - 1), "round").SetEnabled(item.minutes > 0);
            Ui.Label(duration, item.minutes == 0 ? T("Off", "Sin reloj") : item.minutes + " min", "minutes");
            new Control(duration, "longer", Mark.Plus, "", () => Time(item.minutes + 1), "round")
                .SetEnabled(item.minutes < Countdown.Limit);
            var times = Ui.Box(body, "pair");
            foreach (int durationValue in new[] { 0, 1, 3, 5, 10, 25 })
            {
                var choice = new Control(times, "duration-" + durationValue, Mark.None,
                    durationValue == 0 ? T("Off", "Sin") : durationValue.ToString(), () => Time(durationValue));
                choice.EnableInClassList("selected", item.minutes == durationValue);
            }
            var row = Ui.Box(body, "row");
            new Control(row, "move-up", Mark.Up, "", () => Move(-1), "round") { tooltip = T("Move up", "Subir") }
                .SetEnabled(cursor > 0);
            new Control(row, "move-down", Mark.Down, "", () => Move(1), "round") { tooltip = T("Move down", "Bajar") }
                .SetEnabled(cursor + 1 < draft.steps.Length);
            new Control(row, "remove-step", Mark.Delete, "", () =>
            {
                dirty = true;
                Array.Copy(draft.steps, cursor + 1, draft.steps, cursor, draft.steps.Length - cursor - 1);
                Array.Resize(ref draft.steps, draft.steps.Length - 1);
                cursor = Math.Min(cursor, draft.steps.Length - 1);
                ShowEditor();
            }, "round") { tooltip = T("Remove step", "Quitar paso") }.SetEnabled(draft.steps.Length > 1);
            new Control(row, "add-step", Mark.Plus, T("Add step", "Añadir paso"), () =>
            {
                dirty = true;
                cursor = draft.steps.Length;
                Array.Resize(ref draft.steps, cursor + 1);
                draft.steps[cursor] = new RoutineStep("");
                ShowEditor();
            }, "primary").SetEnabled(draft.steps.Length < Routine.StepLimit);

            void Time(int value)
            {
                dirty = true;
                item.minutes = value;
                ShowEditor();
            }
            void Move(int offset)
            {
                dirty = true;
                draft.steps[cursor] = draft.steps[cursor + offset];
                cursor += offset;
                draft.steps[cursor] = item;
                ShowEditor();
            }
        }

        private void ChooseCover()
        {
            Page("covers", ShowEditor);
            Heading(T("Choose a cover", "Elige una portada"));
            string[] labels = { T("Automatic initials", "Iniciales automáticas"), T("Tea", "Té"),
                T("Travel", "Viaje"), T("Home", "Hogar"), T("Coffee", "Café"),
                T("Exercise", "Ejercicio"), T("Tasks", "Tareas") };
            string title = string.IsNullOrWhiteSpace(draft.title) ? T("My routine", "Mi rutina") : draft.title;
            VisualElement row = body;
            for (int i = 0; i < Routine.CoverCount; ++i)
            {
                if (i % 3 == 1) row = Ui.Box(body, "cover-options");
                int id = i;
                var button = new Control(row, "cover-" + id, Mark.None, "", () =>
                {
                    dirty |= draft.cover != id;
                    draft.cover = id;
                    ShowEditor();
                }, id == 0 ? "auto-cover" : "cover-choice");
                button.EnableInClassList("selected", id == draft.cover);
                var picture = Ui.Box(button, "cover-preview");
                picture.pickingMode = PickingMode.Ignore;
                CoverArt.Draw(picture, id, title, true);
                Ui.Label(button, labels[id], "cover-name");
            }
        }

        private void Field(bool title, string initial, string placeholder, Action<string> write)
        {
            var row = Ui.Box(body, "input-row");
            int limit = title ? Routine.TitleLimit : Routine.TextLimit;
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            var field = new Control(row, title ? "name" : "step", Mark.None,
                initial.Length > 0 ? initial : placeholder, () => Type(initial), "type-field");
#else
            var field = Ui.Add(row, new TextField
            {
                name = title ? "name" : "step",
                maxLength = limit,
                value = initial,
                multiline = !title
            }, "field");
            field.textEdition.placeholder = placeholder;
            field.RegisterValueChangedCallback(e =>
            {
                string line = e.newValue.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
                if (line != e.newValue) field.SetValueWithoutNotify(line);
                write(line);
                dirty = true;
            });
#endif
            row.EnableInClassList("multiline", !title);
            new Control(row, title ? "name-keys" : "step-keys", Mark.Keyboard, "", () =>
                Type(title ? draft.title : draft.steps[cursor].text), "round").tooltip = T("Open keyboard", "Abrir teclado");
            void Type(string text) => KeyboardPage(title, text, limit, write, text.Length == 0, false);
        }

        private void KeyboardPage(bool title, string input, int limit, Action<string> write, bool caps, bool symbols)
        {
            Page("keyboard-page", ShowEditor);
            Heading(title ? T("Routine name", "Nombre de rutina") : T("Step", "Paso") + " " + (cursor + 1));
            new Control(header, "accept-text", Mark.Check, T("Done", "Listo"), () =>
            {
                write(input);
                dirty = true;
                ShowEditor();
            }, "accent");
            var line = Ui.Label(body, input + "│", "typing");
            string[] rows = symbols ? new[] { "1234567890", "áéíóúü¡!¿?", ".,-+:/()" }
                : new[] { "qwertyuiop", "asdfghjklñ", "zxcvbnm" };
            foreach (string chars in rows)
            {
                var row = Ui.Box(body, "keys");
                foreach (char ch in chars)
                {
                    string key = (caps ? char.ToUpperInvariant(ch) : ch).ToString();
                    new Control(row, "key-" + ch, Mark.None, key, () => Append(key));
                }
            }
            var last = Ui.Box(body, "keys");
            new Control(last, "caps", Mark.Up, "", () => Reload(!caps, symbols)).EnableInClassList("selected", caps);
            new Control(last, "symbols", Mark.None, symbols ? "ABC" : "123", () => Reload(caps, !symbols));
            new Control(last, "space", Mark.None, T("Space", "Espacio"), () => Append(" "), "space");
            new Control(last, "erase", Mark.Back, "", () =>
            {
                if (input.Length == 0) return;
                int length = input.Length;
                input = input.Substring(0, length > 1 && char.IsSurrogatePair(input, length - 2) ? length - 2 : length - 1);
                line.text = input + "│";
            });
            void Append(string character)
            {
                if (input.Length >= limit) return;
                input += character;
                line.text = input + "│";
                if (caps) Reload(false, symbols);
            }
            void Reload(bool upper, bool numeric) => KeyboardPage(title, input, limit, write, upper, numeric);
        }
    }
}
