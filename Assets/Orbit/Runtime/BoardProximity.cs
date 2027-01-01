using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private readonly ArrivalGate[] arrivals = { new ArrivalGate(), new ArrivalGate(), new ArrivalGate() };
        private readonly float[] keepOpen = new float[BoardState.Slots];
        private readonly ArrivalGate sampleWalk = new ArrivalGate();
        private int walking = -1;
        private float walkStart, walkRange;
        private FloatingCue proximityNotice;
        private FloatingCue Notice => proximityNotice ??=
            new FloatingCue(session.Camera, session.Spatial, "Nearby reminder", Mark.Bell);

        private void Proximity(QuickCard card)
        {
            int i = card.slot;
            var placement = placements[i];
            int choice = placement.RadiusCm;
            var body = Page("nearby-page", T("Remind me nearby", "Avísame al acercarme"), () => Actions(card));
            var hero = Ui.Box(body, "near-hero");
            hero.Add(new OrbitIcon(Mark.Bell));
            Ui.Label(hero, Summary(card), "near-title");
            var help = Ui.Label(body, "", "near-description");
            var ranges = Ui.Box(body, "pair");
            ranges.AddToClassList("range-choice");
            Control apply = null, demo = null;
            var buttons = new Control[4];
            for (int n = 0; n < buttons.Length; n++)
            {
                int value = n * 100;
                buttons[n] = new Control(ranges, "radius-" + n, Mark.None, n == 0 ? T("Off", "No") :
                    n + " m", () => { choice = value; UpdateChoice(); });
            }
            var row = Ui.Box(body, "row");
            demo = new Control(row, "walk-preview", Mark.Play, T("Preview", "Simular"), () =>
            {
                walking = i;
                walkRange = choice * .01f;
                walkStart = Time.unscaledTime;
                sampleWalk.Reset();
                ShowCards();
            });
            apply = new Control(row, "save-radius", Mark.Check, "", () =>
            {
                arrivals[i].Reset();
                keepOpen[i] = 0;
                ShowCards();
                placement.RemindAt(choice);
            }, "primary");
            UpdateChoice();

            void UpdateChoice()
            {
                for (int n = 0; n < buttons.Length; n++)
                    buttons[n].EnableInClassList("selected", n * 100 == choice);
                bool pin = choice > 0 && !Panels[i].IsPinned;
                apply.Set(Mark.Check, pin ? T("Pin here and save", "Fijar aquí y guardar") : T("Done", "Listo"));
                demo.SetEnabled(choice > 0);
                help.text = choice == 0 ? T("No distance alerts. Releasing the pin also turns reminders off.",
                    "Sin avisos de distancia. Al soltar la chincheta también se desactiva el aviso.") :
                    !pin && !placement.Located ? T("Waiting for the saved place. Alerts pause while tracking is lost.",
                        "Buscando el lugar guardado. Sin seguimiento, los avisos se pausan.") :
                    T("It folds when you leave and opens when you return. Keep this space open in Orbit.",
                        "Se recoge al alejarte y se abre al volver. Mantén este espacio abierto en Orbit.");
            }
        }

        private void TickProximity()
        {
            if (modal)
            {
                CancelWalk();
                proximityNotice?.Hide();
                return;
            }
            var eye = session.Camera.transform.localPosition;
            for (int i = 0; i < BoardState.Slots; i++)
            {
                var place = placements[i];
                var panel = Panels[i];
                if (place == null || !panel.IsVisible) continue;
                float range = place.RadiusCm * .01f;
                bool ready = range > 0 && place.Located && !panel.IsGathered && !panel.InUse;
                float distance = Vector3.Distance(eye, panel.RestingPose.position);
                bool preview = walking == i;
                if (preview)
                {
                    float age = Time.unscaledTime - walkStart;
                    if (panel.InUse || age > 7)
                    {
                        CancelWalk();
                        preview = false;
                    }
                    else
                    {
                        // Preview only the distance input. Never touch the eye, anchor or live gate.
                        ready = true;
                        range = walkRange;
                        distance = Mathf.Lerp(range + 1.4f, range * .55f, Mathf.InverseLerp(1.2f, 4.5f, age));
                        if (sampleWalk.Outside || age < .2f)
                            Notice.Show(T("Walk preview", "Trayecto simulado") + "  ·  " + distance.ToString("0.0") + " m", .5f);
                    }
                }
                var gate = preview ? sampleWalk : arrivals[i];
                if (range == 0) gate.Reset();
                bool arrived = gate.Sample(ready, distance, range, Time.unscaledDeltaTime);
                var card = state.At(i);
                if (arrived)
                {
                    string prefix = preview ? T("Preview", "Simulación") : T("Nearby", "Aquí");
                    Notice.Show(prefix + "  ·  " + Summary(card), preview ? 3f : 4.5f);
                    if (!session.State.muted) session.Environment.Notify();
                }
                if (ready && gate.Outside && (preview || keepOpen[i] <= Time.unscaledTime))
                {
                    int slot = i;
                    if (!panel.IsFolded)
                        panel.Fold(Mark.Bell, Summary(card),
                            T("Opens within ", "Se abre a ") + Mathf.RoundToInt(range) + " m",
                            () => Expand(slot));
                }
                else if (!AmbientCard(i, card, range, preview)) panel.Unfold();
            }
            proximityNotice?.Tick();
        }

        private void Expand(int slot)
        {
            if (walking == slot) CancelWalk();
            keepOpen[slot] = Time.unscaledTime + 15;
            Panels[slot].Unfold();
        }

        private void CancelWalk()
        {
            if (walking < 0) return;
            walking = -1;
            proximityNotice?.Hide();
        }
    }
}
