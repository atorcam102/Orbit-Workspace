using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class RoutineView : IDisposable
    {
        private const string Key = "Orbit.Routines.v2";
        private const string OldKey = "Orbit.Routines.v1";
        private readonly RoutineState state;
        private readonly SpatialPanel[] panels;
        private readonly SpatialPanel center;
        private readonly VisualElement body, header;
        private readonly OrbitEnvironment environment;
        private readonly Action resetLayout;
        private readonly ClockView[] clocks;
        private readonly PanelPlacement[] placements = new PanelPlacement[3];
        private readonly IRoomTracking room;
        private Control stepClock;
        private long lastSecond;
        private Action backAction;
        private string T(string en, string es) => state.spanish ? es : en;
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public RoutineView(SpatialPanel[] panels, Camera camera, Material sky, Action resetLayout)
        {
            this.panels = panels;
            this.resetLayout = resetLayout;
            center = panels[1];
            body = center.Body;
            header = center.Header;
            state = Restore();
            environment = new OrbitEnvironment(camera, sky);
            environment.SetSky(state.environment);
            clocks = new[] { new ClockView(state, panels[0], 0, Change, OpenLinkedStep),
                new ClockView(state, panels[2], 1, Change, OpenLinkedStep) };
#if UNITY_ANDROID && ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            room = new PicoRoomTracking(camera);
#else
            room = null;
#endif
            for (int i = 0; i < placements.Length; i++)
                placements[i] = new PanelPlacement(panels[i], i, room, camera.transform, T, LeaveFocus);
            placements[0].InstallPin();
            placements[2].InstallPin();
            ShowGuide();
            Refresh(Now, true);
        }

        private static RoutineState Restore()
        {
            bool migrate = !PlayerPrefs.HasKey(Key);
            string data = PlayerPrefs.GetString(migrate ? OldKey : Key, "");
            if (data.Length > 0)
            {
                try
                {
                    var value = JsonUtility.FromJson<RoutineState>(data);
                    if (value != null && (migrate ? value.UpgradeFromV1() : value.Valid))
                    {
                        if (migrate) Store(value);
                        return value;
                    }
                }
                catch (ArgumentException) { }
                Debug.LogWarning("Cannot read the saved routine state. Opening the starter routines.");
            }
            return new RoutineState { spanish = Application.systemLanguage == SystemLanguage.Spanish };
        }

        private static void Store(RoutineState state)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        private void Change(Action change)
        {
            change();
            Store(state);
            Refresh(Now, true);
        }

        private void ChangeGuide(Action change)
        {
            Change(change);
            ShowGuide();
        }

        public void Tick()
        {
            room?.Tick(placements[0].UsesCard || placements[1].UsesCard || placements[2].UsesCard);
            foreach (var placement in placements) placement.Tick();
            long now = Now;
            if (now != lastSecond && (state.timers[0].Running || state.timers[1].Running)) Refresh(now, false);
#if ENABLE_INPUT_SYSTEM && !UNITY_ANDROID
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                var open = Array.Find(panels, p => p.HasOptions);
                if (open != null) open.CloseOptions();
                else if (Array.Exists(panels, p => p.IsFocused)) LeaveFocus();
                else backAction?.Invoke();
            }
#endif
        }

        private void Refresh(long now, bool changed)
        {
            lastSecond = now;
            bool notify = false;
            foreach (var clock in clocks)
            {
                notify |= changed ? clock.Changed(now) : clock.Refresh(now, false);
            }
            if (notify && !state.muted) environment.Notify();
            UpdateStepClock(now);
            UpdateDock();
        }

        private void Page(string name, Action back = null)
        {
            center.CloseOptions();
            foreach (var clock in clocks) clock.AllowNavigation(draft == null);
            backAction = back;
            stepClock = null;
            header.Clear();
            body.Clear();
            center.InvalidateButtons();
            Ui.Box(header, "handle").pickingMode = PickingMode.Ignore;
            body.name = name;
            if (back != null)
                new Control(header, "back", Mark.Back, "", back, "round").tooltip = T("Back", "Volver");
        }

        private void LeaveFocus()
        {
            int focused = Array.FindIndex(panels, p => p.IsFocused);
            if (focused >= 0) focus?.Invoke(focused);
        }

        private void OpenLinkedStep(int index)
        {
            if (draft != null || !state.FindStep(state.timers[index], out int list, out int step)) return;
            LeaveFocus();
            if (state.selected != list) Change(() => state.selected = list);
            if (state.Current == step) ShowGuide();
            else Checklist(step / 4, step, index);
        }

        private void Heading(string title)
        {
            Ui.Label(header, title, "page-title");
        }

        private void ShowGuide()
        {
            Page("guide");
            header.Add(new OrbitIcon(Mark.Orbit));
            Ui.Label(header, "Orbit", "wordmark");
            new Control(header, "library", Mark.Library, T("Routines", "Rutinas"), () => Library(state.selected / 4));
            new Control(header, "language", Mark.None, T("ES", "EN"), () =>
            {
                ChangeGuide(() => state.spanish = !state.spanish);
                foreach (var surface in panels) surface.CloseOptions();
                foreach (var placement in placements) placement.RefreshPin();
                BuildDock(hud, focus);
            }, "language").tooltip = T("Español", "English");
            new Control(header, "settings", Mark.Sliders, "", Settings, "round").tooltip = T("Settings", "Ajustes");
            placements[1].InstallPin();
            var list = state.Active;
            int current = state.Current;
            var hero = Ui.Box(body, "hero");
            var art = Ui.Box(hero, "artwork");
            art.style.backgroundImage = Art(list);
            var context = Ui.Box(hero, "context");
            var eyebrow = Ui.Label(context, state.Complete ? T("COMPLETE", "COMPLETADO") :
                T("STEP ", "PASO ") + (current + 1) + " / " + state.StepCount, "eyebrow");
            eyebrow.EnableInClassList("finished", state.Complete);
            var title = Ui.Label(context, list.Title(state.spanish), "routine-title");
            if (title.text.Length > 15) title.AddToClassList("long-title");
            var track = Ui.Box(context, "track");
            for (int i = 0; i < state.StepCount; i++)
            {
                var segment = Ui.Box(track, "segment");
                segment.EnableInClassList("filled", state.Done(i));
                segment.EnableInClassList("current", i == current);
            }

            var detail = Ui.Box(body, "detail");
            var instruction = Ui.Label(detail, state.Complete ? T("All done!", "¡Todo listo!") :
                list.steps[current].Text(state.spanish), "instruction");
            if (instruction.text.Length > 50) instruction.AddToClassList("long-text");
            if (!state.Complete && list.steps[current].minutes > 0)
            {
                stepClock = new Control(detail, "step-timer", Mark.Clock, "", () =>
                    Change(() => state.ToggleStepClock(Now)), "step-timer");
                UpdateStepClock(Now);
            }

            int next = state.PendingFrom(current + 1);
            var peek = Ui.Box(body, "peek");
            peek.Add(new OrbitIcon(next < state.StepCount ? Mark.Arrow : Mark.Check));
            string preview;
            if (state.Complete) preview = T("Every step is checked.", "Has completado todos los pasos.");
            else if (next == state.StepCount) preview = T("Last step", "Último paso");
            else preview = T("Next  ·  ", "Después  ·  ") + list.steps[next].Text(state.spanish);
            Ui.Label(peek, preview, "preview");

            var actions = Ui.Box(body, "row");
            var previous = new Control(actions, "previous", Mark.Back, "", () => ChangeGuide(state.Back), "round");
            previous.SetEnabled(current > 0);
            previous.tooltip = T("Undo previous step", "Deshacer el paso anterior");
            new Control(actions, "steps", Mark.List, T("Steps", "Pasos"), () => Checklist(Math.Min(current, state.StepCount - 1) / 4));
            new Control(actions, "advance", state.Complete ? Mark.Reset : Mark.Check,
                state.Complete ? T("Start again", "Repetir") : T("Done", "Hecho"),
                () => ChangeGuide(state.Advance), "primary");
        }

        private void UpdateStepClock(long now)
        {
            if (stepClock == null || state.Complete) return;
            int i = state.ClockForStep();
            stepClock.SetEnabled(i >= 0);
            if (i < 0)
            {
                stepClock.Set(Mark.Clock, T("Both timers in use", "Los dos relojes están ocupados"));
                return;
            }
            var timer = state.timers[i];
            string id = i == 0 ? "A" : "B";
            int seconds = timer.Seconds(now);
            if (timer.Ready)
                stepClock.Set(Mark.Clock, T("Start ", "Iniciar ") + id + "  ·  " + state.Active.steps[state.Current].minutes + " min");
            else if (seconds == 0) stepClock.Set(Mark.Check, T("Dismiss ", "Aceptar ") + id);
            else stepClock.Set(timer.paused ? Mark.Play : Mark.Pause,
                (timer.paused ? T("Resume ", "Reanudar ") : T("Pause ", "Pausar ")) + id +
                $"  ·  {seconds / 60:00}:{seconds % 60:00}");
        }

        private static Texture2D Art(Routine routine)
        {
            string key = Array.IndexOf(RoutineLibrary.Originals, routine) >= 0 ? routine.id : "custom";
            return Resources.Load<Texture2D>("Artwork/" + key);
        }

        public void Dispose()
        {
            foreach (var placement in placements) placement.Dispose();
            room?.Dispose();
            environment.Dispose();
        }
    }
}
