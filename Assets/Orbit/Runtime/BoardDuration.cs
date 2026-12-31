using System;
using Orbit.Core;
using UnityEngine.UIElements;
#if ENABLE_INPUT_SYSTEM && !UNITY_ANDROID
using UnityEngine.InputSystem;
using NumberKey = UnityEngine.InputSystem.Key;
#endif

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private Action durationInput;

        private void EditDuration(QuickCard card)
        {
            bool alarm = card.kind == CardKind.Time;
            if (!alarm && !card.clock.Ready) return;
            var body = Page("duration-page", alarm ? T("Daily alarm", "Alarma diaria") : T("Set time", "Ajustar tiempo"), ShowCards);
            var preview = Ui.Box(body, "duration-preview");
            Ui.Label(preview, alarm ? T("HOURS  /  MINUTES", "HORAS  /  MINUTOS") :
                T("MINUTES  /  SECONDS", "MINUTOS  /  SEGUNDOS"), "overline");
            var value = Ui.Label(preview, "", "duration-value");
            var hint = Ui.Label(preview, "", "duration-hint");
            int typed = 0;
            bool edited = false;
            int seconds = alarm ? (card.alarm > 0 ? card.alarm - 1 : 7 * 60) : card.clock.DurationSeconds;
            var apply = new Control(preview, "duration-save", Mark.Check, T("Set", "Guardar"), () => Apply(false));
            var play = new Control(preview, "duration-play", alarm ? Mark.Muted : Mark.Play,
                alarm ? T("Turn off", "Desactivar") : T("Start", "Iniciar"), () => Apply(true), "accent");
            var pad = Ui.Box(body, "number-pad");

            void Refresh()
            {
                bool invalid = edited && (typed % 100 >= 60 || (alarm && typed / 100 >= 24));
                int display = edited ? typed : seconds / 60 * 100 + seconds % 60;
                value.text = $"{display / 100:00}:{display % 100:00}";
                hint.text = alarm ? invalid ? T("Use 00:00 to 23:59.", "De 00:00 a 23:59.") :
                    T("While Orbit is open.", "Con Orbit abierto.") :
                    invalid ? T("Seconds must be under 60.", "Los segundos van de 00 a 59.") :
                    T("Type 230 for 2 min 30 sec.", "Marca 230 para 2 min y 30 s.");
                hint.EnableInClassList("invalid-time", invalid);
                if (edited) seconds = typed / 100 * 60 + typed % 100;
                play.SetEnabled(alarm ? card.alarm != 0 : !invalid && seconds > 0);
                apply.SetEnabled(!invalid && (alarm || seconds > 0));
            }

            void Input(int key)
            {
                if (key >= 0 && typed >= 1000) return;
                if (key < 0 && !edited) typed = seconds / 60 * 100 + seconds % 60;
                typed = key == -2 ? 0 : key == -1 ? typed / 10 : typed * 10 + key;
                edited = true;
                Refresh();
            }

            void Apply(bool start)
            {
                if (!modal || launcher.Body.name != "duration-page") return;
                if (alarm)
                {
                    if (!start && (typed % 100 >= 60 || seconds >= 1440)) return;
                    int value = start ? 0 : seconds + 1;
                    if (value != card.alarm) card.rangOn = 0;
                    card.alarm = value;
                    Commit(card);
                    return;
                }
                if (seconds <= 0 || typed % 100 >= 60 || !card.clock.Ready) return;
                card.clock.ResetSeconds(seconds);
                if (start) card.clock.ToggleAt(Now);
                Commit(card);
                UpdateClocks(Now);
            }

            for (int i = 0; i < 4; i++)
            {
                var row = Ui.Box(pad, "num-row");
                for (int j = 0; j < 3; j++)
                {
                    int digit = i < 3 ? 3 * i + j + 1 : j == 0 ? -2 : j == 1 ? 0 : -1;
                    string label = digit == -2 ? "C" : digit == -1 ? "" : digit.ToString();
                    string id = digit == -2 ? "clear-time" : digit == -1 ? "erase-time" : "num-" + digit;
                    new Control(row, id, digit == -1 ? Mark.Back : Mark.None, label, () => Input(digit));
                }
            }
            Refresh();

#if ENABLE_INPUT_SYSTEM && !UNITY_ANDROID
            durationInput = () =>
            {
                var keyboard = Keyboard.current;
                if (keyboard == null) return;
                for (int digit = 0; digit < 10; digit++)
                {
                    var top = digit == 0 ? NumberKey.Digit0 : NumberKey.Digit1 + (digit - 1);
                    if (keyboard[top].wasPressedThisFrame || keyboard[NumberKey.Numpad0 + digit].wasPressedThisFrame)
                        Input(digit);
                }
                if (keyboard.backspaceKey.wasPressedThisFrame) Input(-1);
                if (keyboard.deleteKey.wasPressedThisFrame) Input(-2);
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) Apply(false);
            };
#endif
        }
    }
}
