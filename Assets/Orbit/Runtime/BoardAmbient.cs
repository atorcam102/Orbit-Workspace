using System;
using Orbit.Core;
using UnityEngine;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private const string AmbientKey = "Orbit.Ambient.v1";
        private bool ambient = PlayerPrefs.GetString(AmbientKey) == "on";
        private readonly AttentionGate[] attention = {new AttentionGate(), new AttentionGate(), new AttentionGate()};
        private readonly long[] summaryTick = new long[BoardState.Slots];

        private void ToggleAmbient()
        {
            ambient = !ambient;
            PlayerPrefs.SetString(AmbientKey, ambient ? "on" : "off");
            PlayerPrefs.Save();
            ResetAttention();
            Settings();
        }

        private void ResetAttention()
        {
            foreach (var gate in attention) gate.Reset();
        }

        private bool AmbientCard(int slot, QuickCard card, float radius, bool preview)
        {
            var gate = attention[slot];
            var panel = Panels[slot];
            if (!ambient || radius > 0 || preview)
            {
                gate.Reset();
                return false;
            }
            float alignment = -1;
            if (Device)
            {
                var head = session.Camera.transform;
                var direction = (panel.Surface.position - head.position).normalized;
                alignment = Vector3.Dot(head.forward, direction);
            }
            bool protect = panel.InUse || speakingSlot == slot || placements[slot].Busy ||
                (card.kind == CardKind.Timer && card.clock.SecondsAt(lastTick) == 0);
            if (!gate.Step(protect, panel.HandOver || panel.MouseOver, alignment, Time.unscaledDeltaTime)) return false;
            long second = lastTick / 1000;
            if (panel.IsFolded && summaryTick[slot] == second) return true;
            summaryTick[slot] = second;
            panel.Fold(Icon(card.kind), Summary(card), AmbientSummary(card), () =>
            {
                gate.Reset();
                panel.Unfold();
            });
            return true;
        }

        private string AmbientSummary(QuickCard card)
        {
            var today = DateTime.Now;
            switch (card.kind)
            {
                case CardKind.Timer:
                    return FormatTime(card.clock.SecondsAt(lastTick)) +
                        (card.clock.paused ? T("  ·  Paused", "  ·  En pausa") : "");
                case CardKind.Time:
                    return card.twelveHour ? today.ToString("h:mm") + (today.Hour < 12 ? " AM" : " PM") :
                        today.ToString("HH:mm");
                case CardKind.List:
                    return card.Completed + " / " + card.items.Count + T(" done", " hechos");
                case CardKind.Habit:
                    return DayBook.At(card, today) == null ? T("Today", "Hoy") : T("Done today", "Hecho hoy");
                case CardKind.Calendar:
                    return DayBook.At(card, today)?.note ?? today.Day + " " + Month(today);
                default:
                    return Device ? T("Look here to open", "Mira aquí para abrir") :
                        T("Hover to open", "Acerca el cursor");
            }
        }
    }
}
