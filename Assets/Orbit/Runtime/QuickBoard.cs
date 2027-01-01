using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Only the three physical slots have tracking links. The launcher can always be summoned again.
    internal sealed partial class QuickBoard : IDisposable
    {
        private const string Key = "Orbit.Board.v1";
        private readonly WorkspaceSession session;
        private readonly Action openRoutines;
        private BoardState state;
        private readonly PanelPlacement[] placements = new PanelPlacement[BoardState.Slots];
        private readonly int[] pages = new int[BoardState.Slots];
        private readonly bool[] counting = new bool[BoardState.Slots];
        private readonly Action<long>[] clocks = new Action<long>[BoardState.Slots];
        private readonly Control[] shortcuts = new Control[BoardState.Slots];
        private readonly SpatialPanel launcher;
        private VisualElement desktop;
        private Action back;
        private int focused = -1;
        private long nextTick, lastTick;
        private bool modal;
        public SpatialPanel[] Panels { get; } = new SpatialPanel[BoardState.Slots + 1];

        private bool Device => session.Room != null;
        private string T(string en, string es) => session.T(en, es);
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        private bool Any => state.cards.Exists(c => c.slot >= 0);
        private string Name(CardKind kind) => kind switch
        {
            CardKind.Note => T("Note", "Nota"),
            CardKind.List => T("List", "Lista"),
            CardKind.Voice => T("Voice note", "Nota de voz"),
            CardKind.Time => T("Clock", "Reloj"),
            CardKind.Calendar => T("Calendar", "Calendario"),
            CardKind.Habit => T("Habit", "Hábito"),
            CardKind.Photo => T("Photo", "Foto"),
            _ => T("Timer", "Temporizador")
        };

        private static Mark Icon(CardKind kind) => kind switch
        {
            CardKind.Note => Mark.Note,
            CardKind.List => Mark.List,
            CardKind.Voice => Mark.Mic,
            CardKind.Time => Mark.Time,
            CardKind.Calendar => Mark.Calendar,
            CardKind.Habit => Mark.Habit,
            CardKind.Photo => Mark.Photo,
            _ => Mark.Clock
        };

        public QuickBoard(Transform parent, PanelSettings settings, StyleSheet style, WorkspaceSession session,
            Action openRoutines)
        {
            this.session = session;
            this.openRoutines = openRoutines;
            LoadSpaces();
            for (int i = 0; i < BoardState.Slots; i++)
            {
                var panel = new SpatialPanel(parent, settings, style, "Panel " + i, "", "", i - 1, "Quick");
                Panels[i] = panel;
                if (spaces.active != 0) panel.SelectLayout(Scope(spaces.active), null);
                if (state.At(i) != null) InstallPlacement(i);
            }
            FitDesktop();
            launcher = new SpatialPanel(parent, settings, style, "Launcher", "", "", 0, "Launcher");
            Panels[BoardState.Slots] = launcher;
        }

        public void FitDesktop()
        {
            if (Device) return;
            for (int i = 0; i < BoardState.Slots; i++) Panels[i].SetDesktop(session.Camera);
        }

        private void Save()
        {
            state.revision = state.revision == int.MaxValue ? 1 : state.revision + 1;
            LocalSnapshot.Write(Key + Scope(spaces.active), state);
        }

        private void InstallPlacement(int i, bool newSlot = false)
        {
            arrivals[i].Reset();
            keepOpen[i] = 0;
            attention[i].Reset();
            placements[i] = new PanelPlacement(Panels[i], i, session.Room, session.Camera.transform, T,
                () => Focus(-1), true, newSlot, Scope(spaces.active));
        }

        public void SetActive(bool active)
        {
            if (!active)
            {
                InterruptAudio();
                ClosePicker();
                proximityNotice?.Hide();
                foreach (var panel in Panels) panel.SetVisible(false);
                foreach (var place in placements) place?.HidePreview();
                desktop = null;
                return;
            }
            RefreshSlots();
            if (firstVisit)
            {
                firstVisit = false;
                if (ResumeDraft()) return;
            }
            if (Any) ShowCards();
            else Home();
        }

        private void Show(QuickCard card)
        {
            if (!state.Show(card)) return;
            int i = card.slot;
            InstallPlacement(i, true);
            if (!Panels[i].IsPinned)
            {
                placements[i].ResetSlot();
                var view = PanelSpacing.View(session.Camera.transform);
                var occupied = Array.ConvertAll(placements, p => p != null);
                var location = PanelSpacing.Choose(i - 1, view, Panels, occupied, out bool compact);
                if (compact) placements[i].SetSize(true);
                Panels[i].PlaceNew(location, view);
            }
            Save();
            RefreshSlots();
            focused = -1;
            ShowCards();
        }

        // Full boards save new tools first. An exchange never evicts a pin or an active timer.
        private bool AddTool(QuickCard card)
        {
            if (state.cards.Count >= BoardState.Capacity || !card.Valid) return false;
            if (state.FreeSlot >= 0) { Show(card); return card.slot >= 0; }
            if (!state.Keep(card)) return false;
            Save();
            ChooseSlot(card, 0);
            return true;
        }

        private bool AddMedia(QuickCard card, byte[] bytes)
        {
            bool voice = card.kind == CardKind.Voice;
            try
            {
                card.media = LocalMedia.Write(Application.persistentDataPath, bytes, voice);
                if (AddTool(card)) return true;
                LocalMedia.Remove(Application.persistentDataPath, card.media, voice);
            }
            catch (Exception ex) when (LocalMedia.FileError(ex)) { }
            return false;
        }

        private bool DeleteMedia(QuickCard card)
        {
            if (string.IsNullOrEmpty(card.media)) return true;
            foreach (var board in boards)
                if (board != null && board.cards.Exists(c => c != card && c.media == card.media))
                    return true;
            try { LocalMedia.Remove(Application.persistentDataPath, card.media, card.kind == CardKind.Voice); }
            catch (System.IO.DirectoryNotFoundException) { return true; }
            catch (Exception ex) when (LocalMedia.FileError(ex))
            {
                var tip = launcher.Body.Q<Label>(className: "board-tip");
                if (tip != null) tip.text = T("Could not remove the file. Try again.",
                    "No se pudo borrar el archivo. Vuelve a intentarlo.");
                return false;
            }
            return true;
        }

        private void Exchange(QuickCard visible, QuickCard saved)
        {
            int i = visible.slot;
            if (i < 0 || Panels[i].IsPinned || placements[i].Busy || !state.Exchange(visible, saved)) return;
            // The chosen free-standing surface keeps its location and size.
            monthOffset[i] = 0;
            pages[i] = 0;
            counting[i] = false;
            focused = -1;
            Save();
            Draw(i);
            ShowCards();
        }

        private void Remove(QuickCard card, bool delete)
        {
            int i = card.slot;
            if (!state.cards.Contains(card) || (i >= 0 && (Panels[i].IsPinned || placements[i].Busy ||
                (!delete && !card.Storable)))) return;
            if (delete && !DeleteMedia(card)) return;
            if (i >= 0)
            {
                var place = placements[i];
                place.ResetSlot();
                place.Dispose();
                placements[i] = null;
                pages[i] = 0;
                counting[i] = false;
                clocks[i] = null;
            }
            if (delete) state.cards.Remove(card);
            else state.Store(card);
            Save();
            if (i < 0) { Stored(); return; }
            RefreshSlots();
            focused = -1;
            if (Any) ShowCards();
            else Home();
        }

        private void RefreshSlots()
        {
            for (int i = 0; i < BoardState.Slots; i++) Draw(i);
        }

        private void ShowCards()
        {
            ResetAttention();
            InterruptAudio();
            ClosePicker();
            EndSpotView();
            modal = false;
            durationInput = null;
            back = null;
            launcher.SetVisible(false);
            launcher.Header.Clear();
            launcher.Body.Clear();
            Focus(focused);
        }

        private void Focus(int index)
        {
            focused = index;
            for (int i = 0; i < BoardState.Slots; i++)
            {
                var panel = Panels[i];
                panel.SetFocused(i == focused);
                panel.SetVisible(!modal && state.At(i) != null && (focused < 0 || focused == i));
                placements[i]?.RefreshPin();
            }
            BuildDock(desktop);
        }

        public void Gather()
        {
            ResetAttention();
            var eye = Device ? session.Camera.transform : null;
            for (int i = 0; i < BoardState.Slots; i++) Panels[i].Reset(eye);
            PlayerPrefs.Save();
            if (modal)
            {
                // A double pinch can bring a draft back into view without discarding it.
                launcher.Reset(eye);
                if (launcher.Body.name != "board-settings") return;
            }
            focused = -1;
            if (Any) ShowCards();
            else Home();
        }

        public void BuildDock(VisualElement overlay)
        {
            if (overlay == null) return;
            desktop = overlay;
            desktop.Clear();
            Array.Clear(shortcuts, 0, shortcuts.Length);
            if (modal) return;
            desktop.AddToClassList("daily-hud");
            var dock = Ui.Box(desktop, "shelf");
            new Control(dock, "new-panel", state.FreeSlot >= 0 ? Mark.Plus : Mark.Orbit, state.FreeSlot >= 0 ? T("New", "Crear") : T("Home", "Inicio"), Home);
            Ui.Box(dock, "divider");
            for (int i = 0; i < BoardState.Slots; i++)
            {
                int slot = i;
                var card = state.At(i);
                if (card == null) continue;
                var button = new Control(dock, "show-" + i, Icon(card.kind), Summary(card),
                    () => Focus(focused == slot ? -1 : slot));
                button.AddToClassList("board-shortcut");
                button.AddToClassList(card.kind.ToString());
                button.EnableInClassList("selected", focused == i);
                button.tooltip = focused == i ? T("Show all panels", "Mostrar todos") :
                    card.text.Length == 0 ? T("Focus", "Acercar") : card.text;
                shortcuts[i] = button;
                UpdateShortcut(i, card, Now);
            }
            Ui.Box(dock, "divider");
            new Control(dock, "gather", Mark.Center, T("Gather", "Reunir"), Gather);
        }

        private void UpdateShortcut(int i, QuickCard card, long now)
        {
            var button = shortcuts[i];
            if (button == null || card.kind != CardKind.Timer) return;
            var clock = card.clock;
            int seconds = clock.SecondsAt(now);
            button.EnableInClassList("alarm", seconds == 0);
            if (seconds == 0) button.Set(Mark.Check, T("Done", "Listo"));
            else if (!clock.Ready) button.Set(clock.paused ? Mark.Pause : Mark.Clock, FormatTime(seconds));
            else button.Set(Mark.Clock, Summary(card));
        }

        private void UpdateClocks(long now)
        {
            nextTick = long.MaxValue;
            for (int i = 0; i < BoardState.Slots; i++)
            {
                var card = state.At(i);
                if (card == null || card.kind != CardKind.Timer) continue;
                int left = card.clock.SecondsAt(now);
                if (counting[i] && left == 0) session.Notify(Summary(card));
                counting[i] = card.clock.Running && left > 0;
                nextTick = Math.Min(nextTick, card.clock.NextChange(now));
                clocks[i]?.Invoke(now);
                UpdateShortcut(i, card, now);
            }
        }

        public void Tick(bool active)
        {
            long now = Now;
            if (now >= nextTick || now < lastTick) UpdateClocks(now);
            TickOtherTimers(now);
            TickDates(now);
            lastTick = now;
            if (!active) return;
            session.Room?.Tick(Array.Exists(placements, p => p != null && p.UsesCard));
            foreach (var place in placements) place?.Tick();
            TickPicker();
            voiceFrame?.Invoke();
            TickProximity();
            TickSpaces();
            if (modal) TickSpot();
            if (modal) durationInput?.Invoke();
#if ENABLE_INPUT_SYSTEM && !UNITY_ANDROID
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (modal) back?.Invoke();
                else
                {
                    var open = Array.Find(Panels, p => p.IsVisible && p.HasOptions);
                    if (open != null) open.CloseOptions();
                    else if (focused >= 0) Focus(-1);
                    else Home();
                }
            }
#endif
        }

        public void Dispose()
        {
            disposed = true;
            audio.Dispose();
            ClosePicker();
            foreach (var photo in photos) if (photo != null) UnityEngine.Object.Destroy(photo);
            targetLabel?.Dispose();
            proximityNotice?.Dispose();
            foreach (var place in placements) place?.Dispose();
        }
    }
}
