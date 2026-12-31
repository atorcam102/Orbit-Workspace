using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed class RoutineView
    {
        private const string Key = "Orbit.Routines.v1";
        private readonly RoutineState state;
        private readonly Button[] choices = new Button[RoutineState.Count];
        private readonly VisualElement[] segments = new VisualElement[RoutineState.Steps];
        private readonly ClockView[] clocks;
        private readonly Label step, instruction, next;
        private readonly Button back, done, language;
        private long lastSecond;
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
        private readonly Button room;
        private bool passthrough;
#endif

        private static readonly string[][] English =
        {
            new[] { "Iced tea", "Put a tea bag in a mug.", "Add hot water. Start timer A for 3 minutes.",
                "Remove the bag when A finishes.", "Let the tea cool. Check it in 10 minutes with B.", "Pour over ice and add lemon." },
            new[] { "Pack a bag", "Pack a change of clothes.", "Add your wash bag.", "Pack your charger.",
                "Check your ID and tickets.", "Take your wallet and keys." },
            new[] { "Tidy up", "Pick a small area. Start B for 10 minutes.", "Clear the surface.",
                "Put away anything that belongs here.", "Move other items back to their rooms.", "Wipe the surface and put the cloth away." }
        };
        private static readonly string[][] Spanish =
        {
            new[] { "Té frío", "Pon una bolsita de té en una taza.", "Añade agua caliente. Inicia A durante 3 minutos.",
                "Retira la bolsita cuando termine A.", "Deja enfriar el té. Usa B para revisarlo en 10 minutos.", "Sirve con hielo y limón." },
            new[] { "Maleta", "Guarda una muda de ropa.", "Añade el neceser.", "Guarda el cargador.",
                "Revisa el DNI y los billetes.", "Coge la cartera y las llaves." },
            new[] { "Ordenar", "Elige una zona pequeña. Inicia B durante 10 minutos.", "Despeja la superficie.",
                "Coloca cada cosa en su sitio.", "Lleva los demás objetos a su habitación.", "Limpia la superficie y guarda el paño." }
        };

        private string T(string en, string es) => state.spanish ? es : en;
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public RoutineView(SpatialPanel[] panels, Camera camera)
        {
            if (PlayerPrefs.HasKey(Key))
            {
                try { state = JsonUtility.FromJson<RoutineState>(PlayerPrefs.GetString(Key)); }
                catch (ArgumentException) { Debug.LogWarning("Invalid local routine data."); }
            }
            if (state == null || !state.Valid)
                state = new RoutineState { spanish = Application.systemLanguage == SystemLanguage.Spanish };

            var center = panels[1];
            language = Ui.Button(center.Header, "", () => Change(() => state.spanish = !state.spanish));
            language.AddToClassList("language");
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            room = Ui.Button(center.Header, "", () =>
            {
                passthrough = !passthrough;
                camera.backgroundColor = Color.clear;
                camera.clearFlags = passthrough ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
                ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = passthrough;
                Refresh();
            });
#endif
            var body = center.Body;
            body.AddToClassList("daily");
            var tabs = Ui.Box(body, "options");
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                choices[i] = Ui.Button(tabs, "", () => Change(() => state.selected = index));
                choices[i].name = "routine-" + i;
            }
            step = Ui.Label(body, "", "eyebrow");
            var track = Ui.Box(body, "track");
            for (int i = 0; i < segments.Length; i++) segments[i] = Ui.Box(track, "segment");
            instruction = Ui.Label(body, "", "instruction");
            next = Ui.Label(body, "", "next");
            var actions = Ui.Box(body, "options");
            back = Ui.Button(actions, "", () => Change(state.Back));
            done = Ui.Button(actions, "", () => Change(state.Advance));
            done.name = "advance";
            done.AddToClassList("primary");
            clocks = new[] { new ClockView(this, panels[0], 0), new ClockView(this, panels[2], 1) };
            Refresh();
        }

        private void Change(Action change)
        {
            change();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
            Refresh();
        }

        private void Refresh()
        {
            var routines = state.spanish ? Spanish : English;
            var list = routines[state.selected];
            int current = state.Current;
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i].text = routines[i][0];
                choices[i].EnableInClassList("selected", i == state.selected);
            }
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].EnableInClassList("filled", i < current);
                segments[i].EnableInClassList("current", i == current);
            }
            step.text = state.Complete ? T("COMPLETE", "COMPLETADO") :
                T("STEP ", "PASO ") + (current + 1) + " / " + RoutineState.Steps;
            instruction.text = state.Complete ? T("All done!", "¡Listo!") : list[current + 1];
            next.text = current + 2 < list.Length ? T("Next  ·  ", "Después  ·  ") + list[current + 2] : "";
            back.SetEnabled(current > 0);
            back.text = T("Back", "Atrás");
            done.text = state.Complete ? T("Start again", "Repetir") : T("Done", "Hecho");
            language.text = T("ES", "EN");
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            room.text = passthrough ? T("Sky", "Cielo") : T("Room", "Entorno");
#endif
            lastSecond = Now;
            foreach (var clock in clocks) clock.Refresh(lastSecond);
        }

        public void Tick()
        {
            long now = Now;
            if (lastSecond == now) return;
            lastSecond = now;
            foreach (var clock in clocks) clock.Refresh(now);
        }

        public void Dispose()
        {
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            if (passthrough) ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = false;
#endif
        }

        private sealed class ClockView
        {
            private readonly RoutineView owner;
            private readonly Countdown timer;
            private readonly Label digits, status;
            private readonly Button minus, plus, toggle, reset;

            public ClockView(RoutineView owner, SpatialPanel panel, int index)
            {
                this.owner = owner;
                timer = owner.state.timers[index];
                var body = panel.Body;
                body.AddToClassList("daily");
                status = Ui.Label(body, "", "eyebrow");
                digits = Ui.Label(body, "", "digits");
                var adjust = Ui.Box(body, "options");
                minus = Ui.Button(adjust, "- 1 min", () => owner.Change(() => timer.Reset(timer.minutes - 1)));
                plus = Ui.Button(adjust, "+ 1 min", () => owner.Change(() => timer.Reset(timer.minutes + 1)));
                var row = Ui.Box(body, "options");
                reset = Ui.Button(row, "", () => owner.Change(() => timer.Reset(timer.minutes)));
                toggle = Ui.Button(row, "", () => owner.Change(() => timer.Toggle(Now)));
                toggle.AddToClassList("primary");
                toggle.name = "toggle";
            }

            public void Refresh(long now)
            {
                int seconds = timer.Seconds(now);
                bool ready = !timer.Running && seconds == timer.minutes * 60;
                digits.text = $"{seconds / 60:00}:{seconds % 60:00}";
                digits.EnableInClassList("elapsed", seconds == 0);
                status.text = seconds == 0 ? owner.T("TIME'S UP", "TIEMPO") : timer.Running ?
                    owner.T("RUNNING", "EN MARCHA") : ready ? owner.T("READY", "LISTO") : owner.T("PAUSED", "EN PAUSA");
                toggle.text = seconds == 0 ? "OK" : timer.Running ? owner.T("Pause", "Pausa") :
                    ready ? owner.T("Start", "Iniciar") : owner.T("Resume", "Seguir");
                minus.SetEnabled(ready && timer.minutes > 1);
                plus.SetEnabled(ready && timer.minutes < 99);
                reset.text = owner.T("Reset", "Reiniciar");
            }
        }
    }
}
