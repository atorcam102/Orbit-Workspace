using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class RoutineView
    {
        private void Pages(int page, int count, Action<int> open)
        {
            int pages = (count + 3) / 4;
            if (pages <= 1) return;
            var row = Ui.Box(body, "pages");
            new Control(row, "page-back", Mark.Back, "", () => open(page - 1), "round").SetEnabled(page > 0);
            Ui.Label(row, $"{page + 1} / {pages}", "page-count");
            new Control(row, "page-next", Mark.Forward, "", () => open(page + 1), "round").SetEnabled(page + 1 < pages);
        }

        private void Library(int page)
        {
            Page("library-page", ShowGuide);
            Heading(T("My routines", "Mis rutinas"));
            var create = new Control(header, "create", Mark.Plus, T("New", "Nueva"), () => Edit(false, false), "accent");
            create.SetEnabled(state.CanAdd);
            Ui.Label(body, state.CanAdd ? T("Pick up where you left off.", "Continúa donde lo dejaste.")
                : T("Library full. Edit or remove a personal routine.", "Biblioteca llena. Edita o elimina una rutina propia."), "subtitle");
            for (int i = page * 4; i < Mathf.Min(state.Count, (page + 1) * 4); i++)
            {
                int index = i;
                var item = state.At(i);
                var tile = new Control(body, "routine-" + i, Mark.None, "", () => ChangeGuide(() => state.selected = index), "tile");
                tile.EnableInClassList("selected", i == state.selected);
                var thumbnail = Ui.Box(tile, "thumbnail");
                CoverArt.Draw(thumbnail, item.cover, item.Title(state.spanish), true);
                thumbnail.pickingMode = PickingMode.Ignore;
                Ui.Label(tile, item.Title(state.spanish), "item-title");
                int done = state.CheckedCount(i);
                Ui.Label(tile, $"{done} / {item.steps.Length}", "counter");
                tile.Add(new OrbitIcon(done == item.steps.Length ? Mark.Check : Mark.Forward));
            }
            Pages(page, state.Count, Library);
        }

        private void Checklist(int page) => Checklist(page, -1, -1);

        private void Checklist(int page, int linkedStep, int clock)
        {
            Page("checklist", ShowGuide);
            Heading(state.Active.Title(state.spanish));
            bool mine = state.IsPersonal;
            var edit = new Control(header, "edit", mine ? Mark.Edit : Mark.Copy, mine ? T("Edit", "Editar") : T("Copy", "Copiar"),
                () => Edit(true, mine));
            edit.SetEnabled(mine || state.CanAdd);
            string hint = linkedStep < 0 ? T("Check steps in any order.", "Marca los pasos en el orden que prefieras.")
                : T("Timer ", "Reloj ") + (clock == 0 ? "A" : "B") + T("  ·  Step ", "  ·  Paso ") + (linkedStep + 1);
            Ui.Label(body, hint, "subtitle");
            for (int i = page * 4; i < Mathf.Min(state.StepCount, (page + 1) * 4); i++)
            {
                int index = i;
                var step = state.Active.steps[index];
                var tile = new Control(body, "check-" + i, Mark.None, "", () =>
                {
                    Change(() => state.Check(index));
                    Checklist(page);
                }, "tile");
                var tick = Ui.Box(tile, "tick");
                tick.pickingMode = PickingMode.Ignore;
                if (state.Done(i)) tick.Add(new OrbitIcon(Mark.Check));
                tile.EnableInClassList("checked", state.Done(i));
                tile.EnableInClassList("selected", i == (linkedStep < 0 ? state.Current : linkedStep));
                Ui.Label(tile, step.Text(state.spanish), "step-line");
                if (step.minutes > 0) Ui.Label(tile, step.minutes + " min", "counter");
            }
            Pages(page, state.StepCount, Checklist);
        }

        private void Settings()
        {
            Page("settings-page", ShowGuide);
            Heading(T("Settings", "Ajustes"));
            Ui.Label(body, T("ENVIRONMENT", "ENTORNO"), "overline");
            var row = Ui.Box(body, "pair");
            void EnvironmentChoice(int id, string label, Mark icon)
            {
                var choice = new Control(row, "sky-" + id, icon, label, () =>
                {
                    environment.SetRoom(false);
                    Change(() => state.environment = id);
                    environment.SetSky(id);
                    Settings();
                });
                choice.EnableInClassList("selected", state.environment == id && !environment.Room);
            }
            EnvironmentChoice(0, T("Night", "Noche"), Mark.Moon);
            EnvironmentChoice(1, T("Dawn", "Alba"), Mark.Sun);
            EnvironmentChoice(2, T("Twilight", "Ocaso"), Mark.Mountain);
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            var room = new Control(body, "passthrough", Mark.Eye, T("View my room", "Ver mi entorno"), () =>
            {
                environment.SetRoom(!environment.Room);
                Settings();
            }, "wide");
            room.EnableInClassList("selected", environment.Room);
#endif
            new Control(body, "sound", state.muted ? Mark.Muted : Mark.Volume,
                state.muted ? T("Timer sound off", "Aviso sonoro desactivado") : T("Timer sound on", "Aviso sonoro activado"), () =>
                {
                    Change(() => state.muted = !state.muted);
                    if (!state.muted) environment.Notify();
                    Settings();
                }, "wide");
            new Control(body, "restore", Mark.Center, T("Reset panel positions", "Restablecer posiciones"), () =>
            {
                resetLayout();
                ShowGuide();
            }, "wide");
            var hint = Ui.Box(body, "help");
            hint.Add(new OrbitIcon(Mark.Hand));
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            string controls = T("Pinch a header to move it. Use the pin to save a place. Pinch twice in empty space to gather all panels.",
                "Mueve el panel con la pinza y fíjalo con la chincheta. Haz dos pinzas en el aire para reunir los paneles.");
#else
            string controls = T("Drag the header. Scroll to adjust distance. Use the pin to change size or save a place. Esc goes back.",
                "Arrastra la barra superior y usa la rueda para ajustar la distancia. La chincheta cambia el tamaño y fija el panel. Esc para volver.");
#endif
            Ui.Label(hint, controls + T(" Alerts only sound inside Orbit.", " Los avisos solo suenan dentro de Orbit."), "help-text");
        }

        private VisualElement hud;
        private Action<int> focus;
        private Control[] shortcuts;

        public void BuildDock(VisualElement overlay, Action<int> toggleFocus)
        {
            if (overlay == null) return;
            hud = overlay;
            focus = toggleFocus;
            hud.Clear();
            hud.AddToClassList("daily-hud");
            var dock = Ui.Box(hud, "shelf");
            shortcuts = new[]
            {
                new Control(dock, "focus-a", Mark.Clock, T("Timer A", "Reloj A"), () => focus(0)),
                new Control(dock, "focus-card", Mark.Orbit, T("Routine", "Rutina"), () => focus(1)),
                new Control(dock, "focus-b", Mark.Clock, T("Timer B", "Reloj B"), () => focus(2))
            };
            Ui.Box(dock, "divider");
            new Control(dock, "reset-layout", Mark.Center, T("Reset layout", "Recolocar"), resetLayout);
            LayoutChanged();
        }

        public void LayoutChanged()
        {
            foreach (var placement in placements) placement.RefreshPin();
            if (shortcuts == null) return;
            for (int i = 0; i < shortcuts.Length; i++)
            {
                bool close = panels[i].IsFocused;
                shortcuts[i].EnableInClassList("selected", close);
                shortcuts[i].tooltip = close ? T("Show all panels", "Mostrar los tres paneles") :
                    T("Focus on this panel", "Ver solo este panel");
            }
            UpdateDock();
        }

        private void UpdateDock()
        {
            if (shortcuts == null) return;
            for (int i = 0; i < 2; i++)
            {
                var timer = state.timers[i];
                bool elapsed = timer.Running && timer.Seconds(lastSecond) == 0;
                var btn = shortcuts[i * 2];
                btn.EnableInClassList("alarm", elapsed);
                string id = i == 0 ? "A" : "B";
                bool hidden = !panels[i * 2].IsFocused && Array.Exists(panels, p => p.IsFocused);
                if (elapsed) btn.Set(Mark.Check, T("Done", "Listo") + " " + id);
                else if (hidden && !timer.Ready)
                {
                    int seconds = timer.Seconds(lastSecond);
                    btn.Set(timer.paused ? Mark.Pause : Mark.Clock, $"{id}  {seconds / 60:00}:{seconds % 60:00}");
                }
                else btn.Set(Mark.Clock, T("Timer ", "Reloj ") + id);
            }
        }
    }
}
