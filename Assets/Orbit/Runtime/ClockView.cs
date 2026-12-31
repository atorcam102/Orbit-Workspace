using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed class Dial : VisualElement
    {
        private readonly Color tint;
        private float fraction;
        private bool elapsed;

        public Dial(int index)
        {
            tint = index == 0 ? new Color32(123, 236, 208, 255) :
                index == 2 ? new Color32(255, 159, 151, 255) : new Color32(198, 180, 255, 255);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            AddToClassList("dial");
        }

        public void UpdateTime(int seconds, int durationSeconds)
        {
            float value = Mathf.Clamp01((float)seconds / durationSeconds);
            if (Mathf.Approximately(value, fraction) && elapsed == (seconds == 0)) return;
            fraction = value;
            elapsed = seconds == 0;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext ctx)
        {
            Vector2 center = contentRect.center;
            float radius = Mathf.Min(center.x, center.y) - 13;
            if (radius <= 0) return;
            Color color = elapsed ? new Color32(255, 192, 106, 255) : tint;
            var p = ctx.painter2D;
            void Arc(float size, float width, Color c, float end)
            {
                p.lineWidth = width;
                p.strokeColor = c;
                p.BeginPath();
                p.Arc(center, size, -90, end - 90);
                p.Stroke();
            }
            p.lineCap = LineCap.Round;
            Arc(radius, 12, new Color(1,1,1,.118f), 360);
            if (fraction > 0 || elapsed)
            {
                float sweep = elapsed ? 360 : Mathf.Max(.35f, 360 * fraction);
                Arc(radius, 20, new Color(color.r,color.g,color.b,.075f), sweep);
                Arc(radius, 10, color, sweep);
                Vector2 end = center + new Vector2(Mathf.Sin(sweep*Mathf.Deg2Rad), -Mathf.Cos(sweep*Mathf.Deg2Rad)) * radius;
                p.fillColor = Color.white;
                p.BeginPath(); p.Arc(end, 7.5f, 0, 360); p.Fill();
            }
            for (int i = 0; i < 60; i++)
            {
                float angle = i * Mathf.PI / 30;
                var dir = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
                bool major = i % 5 == 0;
                p.lineWidth = major ? 2.6f : 1.6f;
                p.strokeColor = new Color(1,1,1,major ? .47f : .19f);
                p.BeginPath();
                p.MoveTo(center + dir * (radius - 17));
                p.LineTo(center + dir * (radius - (major ? 25 : 21)));
                p.Stroke();
            }
        }
    }

    internal sealed class ClockView
    {
        private readonly RoutineState state;
        private readonly Countdown timer;
        private readonly SpatialPanel panel;
        private readonly Action<Action> change;
        private readonly Label title;
        internal string AlertTitle => title.text;
        private readonly Control edit;
        private readonly int index;
        private readonly Action<int> openStep;
        private Dial dial;
        private Label status, digits;
        private Control minus, plus, toggle, reset, linkedStep;
        private bool choosing;
        private bool counting;
        private bool canNavigate = true;
        private string T(string en, string es) => state.spanish ? es : en;

        public ClockView(RoutineState state, SpatialPanel panel, int index, Action<Action> change, Action<int> openStep)
        {
            this.state = state;
            this.index = index;
            this.panel = panel;
            this.change = change;
            this.openStep = openStep;
            timer = state.timers[index];
            Ui.Label(panel.Header, index == 0 ? "A" : "B", "clock-id");
            title = Ui.Label(panel.Header, "", "clock-title");
            edit = new Control(panel.Header, "presets", Mark.Sliders, "", () =>
            {
                choosing = !choosing;
                Draw();
                Refresh(Now);
            }, "round");
            Draw();
        }

        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        private string Name(int id)
        {
            switch (id)
            {
                case 1: return T("Cooking", "Cocina");
                case 2: return T("Laundry", "Lavadora");
                case 3: return T("Break", "Descanso");
                case 4: return T("Focus", "Estudio");
                case 5: return T("Exercise", "Ejercicio");
                default: return T("Timer", "Temporizador");
            }
        }

        private void Draw()
        {
            var body = panel.Body;
            body.Clear();
            panel.InvalidateButtons();
            edit.Set(choosing ? Mark.Close : Mark.Sliders, "");
            edit.tooltip = choosing ? T("Close", "Cerrar") : T("Name and time", "Nombre y duración");
            if (choosing)
            {
                Ui.Label(body, T("LABEL", "NOMBRE"), "overline");
                for (int row = 0; row < 3; row++)
                {
                    var pair = Ui.Box(body, "pair");
                    for (int j = 0; j < 2; j++)
                    {
                        int id = row * 2 + j;
                        var btn = new Control(pair, "tag-" + id, Mark.None, Name(id),
                            () => change(() => timer.preset = id));
                        btn.EnableInClassList("selected", timer.preset == id);
                    }
                }
                Ui.Label(body, T("MINUTES", "MINUTOS"), "overline");
                var durations = Ui.Box(body, "pair");
                foreach (int duration in new[] { 1, 3, 5, 10, 25 })
                {
                    var btn = new Control(durations, "minutes-" + duration, Mark.None, duration.ToString(),
                        () => change(() => timer.Reset(duration)));
                    btn.EnableInClassList("selected", timer.minutes == duration);
                }
                new Control(body, "close-presets", Mark.Check, T("Done", "Listo"), () =>
                {
                    choosing = false;
                    Draw();
                    Refresh(Now);
                }, "primary");
                return;
            }
            dial = new Dial(index);
            body.Add(dial);
            digits = Ui.Label(dial, "", "digits");
            status = Ui.Label(dial, "", "clock-status");
            var adjust = Ui.Box(body, "adjust");
            linkedStep = new Control(adjust, "view-step", Mark.List, "", () => openStep(index));
            linkedStep.SetEnabled(canNavigate);
            minus = new Control(adjust, "minus", Mark.Minus, "1 min",
                () => change(() => timer.Reset(timer.minutes - 1)));
            plus = new Control(adjust, "plus", Mark.Plus, "1 min",
                () => change(() => timer.AddMinute(Now)));
            var actions = Ui.Box(body, "row");
            reset = new Control(actions, "reset", Mark.Reset, "", () => change(timer.Dismiss), "round");
            toggle = new Control(actions, "toggle", Mark.Play, "", () => change(() => timer.Toggle(Now)), "primary");
        }

        public void AllowNavigation(bool allowed)
        {
            canNavigate = allowed;
            linkedStep?.SetEnabled(allowed);
        }

        public bool Changed(long now)
        {
            if (choosing && !timer.Ready) choosing = false;
            if (choosing || dial == null || dial.parent == null) Draw();
            return Refresh(now, true);
        }

        public bool Refresh(long now, bool changed = true)
        {
            if (!changed && !counting) return false;
            int seconds = timer.Seconds(now);
            bool expired = seconds == 0;
            bool notify = counting && expired;
            counting = timer.Running && !expired;
            if (!choosing)
            {
                dial.UpdateTime(seconds, timer.DurationSeconds);
                digits.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
            if (!changed && !expired) return false;
            title.text = !string.IsNullOrEmpty(timer.source)
                ? T(timer.caption, timer.captionEs) : Name(timer.preset);
            edit.SetEnabled(timer.Ready);
            edit.tooltip = !timer.Ready ? T("Reset to edit", "Reinicia para editar")
                : choosing ? T("Close", "Cerrar") : T("Name and time", "Nombre y duración");
            if (choosing) return false;
            status.text = expired ? T("TIME'S UP", "TERMINADO") : counting ?
                T("RUNNING", "EN MARCHA") : timer.Ready ? T("READY", "LISTO") : T("PAUSED", "EN PAUSA");
            panel.Body.EnableInClassList("elapsed", expired);
            if (expired) toggle.Set(Mark.Check, T("Dismiss", "Aceptar"));
            else if (counting) toggle.Set(Mark.Pause, T("Pause", "Pausa"));
            else toggle.Set(Mark.Play, timer.Ready ? T("Start", "Iniciar") : T("Resume", "Seguir"));
            bool linked = state.FindStep(timer, out _, out int step);
            linkedStep.style.display = linked ? DisplayStyle.Flex : DisplayStyle.None;
            minus.style.display = linked ? DisplayStyle.None : DisplayStyle.Flex;
            if (linked)
            {
                linkedStep.Set(Mark.List, T("Step ", "Paso ") + (step + 1));
                linkedStep.tooltip = T("Return to the linked step", "Volver al paso de este reloj");
            }
            minus.SetEnabled(timer.Ready && timer.minutes > 1);
            plus.SetEnabled(timer.minutes < Countdown.Limit);
            reset.tooltip = T("Reset", "Reiniciar");
            reset.SetEnabled(!timer.Ready);
            return notify;
        }
    }
}
