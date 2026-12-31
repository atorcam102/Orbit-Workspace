using System;
using System.Collections.Generic;
using Orbit.Core;
using UnityEngine;

namespace Orbit.Runtime
{
    [Serializable]
    internal sealed class SpaceRecord
    {
        public string title = "";
        public bool linked;
        public SavedPlace center;
    }

    [Serializable]
    internal sealed class WorkspaceSpaces
    {
        public int active;
        public List<SpaceRecord> records = new List<SpaceRecord>
            {new SpaceRecord(), new SpaceRecord(), new SpaceRecord(), new SpaceRecord()};

        public bool Valid(bool device)
        {
            if (records == null || records.Count < 4 || records.Count > SpaceVisits.Limit ||
                active < 0 || active >= records.Count) return false;
            for (int i = 0; i < records.Count; i++)
            {
                var space = records[i];
                if (space?.title == null || space.title.Length > QuickCard.TitleLength ||
                    (i >= 4 && string.IsNullOrWhiteSpace(space.title)) ||
                    (space.linked && (space.center == null || !space.center.Valid(device)))) return false;
            }
            return true;
        }
    }

    internal sealed partial class QuickBoard
    {
        private string SpaceKey => Device ? "Orbit.Spaces.pico.v1" : "Orbit.Spaces.desktop.v1";
        private static string Scope(int id) => id == 0 ? "" : ".space" + id;
        private WorkspaceSpaces spaces;
        private readonly BoardState[] boards = new BoardState[SpaceVisits.Limit];
        private readonly SpaceVisits visits = new SpaceVisits();
        private readonly float[] distances = new float[SpaceVisits.Limit];
        private readonly HashSet<Countdown> background = new HashSet<Countdown>();
        private float nextAreaCheck, lastAreaCheck;
        private long nextBackground;
        private bool spaceOperation;
        private bool CanSwitch => !spaceOperation && !locatingBusy && !Array.Exists(placements, p => p != null && p.Busy);

        private string SpaceName(int id)
        {
            var title = spaces.records[id].title;
            if (title.Length > 0) return title;
            return id == 1 ? T("Kitchen", "Cocina") : id == 2 ? T("Desk", "Escritorio") :
                id == 3 ? T("Bedroom", "Dormitorio") : T("Home", "Inicio");
        }

        private void LoadSpaces()
        {
            spaces = LocalSnapshot.Read<WorkspaceSpaces>(SpaceKey, s => s.Valid(Device)) ?? new WorkspaceSpaces();
            Array.Fill(distances, -1f);
            for (int i = 0; i < spaces.records.Count; i++)
            {
                string key = Key + Scope(i);
                if (LocalSnapshot.Exists(key))
                    boards[i] = LocalSnapshot.Read<BoardState>(key, saved => saved.Valid) ?? new BoardState();
            }
            state = boards[spaces.active] ??= Starter(spaces.active);
            WatchOtherTimers();
        }

        // Seed editable examples only on first entry. An emptied board stays empty.
        private BoardState Starter(int id)
        {
            var board = new BoardState();
            void List(string title, params string[] items)
            {
                var card = new QuickCard {kind = CardKind.List, text = title};
                foreach (var item in items) card.SetItem(card.items.Count, item);
                board.Show(card);
            }
            void Timer(string label, int minutes) => board.Show(new QuickCard
                {kind = CardKind.Timer, text = label, clock = new Countdown(minutes)});
            if (id == 1)
            {
                List(T("Groceries", "La compra"), T("Tea", "Té"), T("Lemons", "Limones"), T("Ice", "Hielo"));
                Timer(T("Steep tea", "Infusión"), 3);
                board.Show(new QuickCard {text = T("Iced tea\nSteep for 3 minutes. Remove the tea bag, add lemon and pour over ice.",
                    "Té frío\nDeja infusionar 3 minutos. Retira la bolsita, añade limón y sirve con hielo.")});
            }
            else if (id == 2)
            {
                List(T("Today", "Hoy"), T("Choose one task", "Elige una tarea"),
                    T("Silence notifications", "Silencia las notificaciones"), T("Take a break", "Haz una pausa"));
                Timer(T("Focus", "Concentración"), 25);
                board.Show(new QuickCard {kind = CardKind.Calendar});
            }
            else if (id == 3)
            {
                List(T("Before bed", "Antes de dormir"), T("Set the alarm", "Pon la alarma"),
                    T("Prepare clothes", "Prepara la ropa"), T("Charge the phone", "Carga el móvil"));
                Timer(T("Read", "Lectura"), 10);
                board.Show(new QuickCard {kind = CardKind.Time});
            }
            if (id != 0) LocalSnapshot.Write(Key + Scope(id), board);
            return board;
        }

        private void OpenSpace(int id, bool automatic = false)
        {
            if (!CanSwitch || id < 0 || id >= spaces.records.Count) return;
            if (id == spaces.active)
            {
                if (Any) ShowCards(); else Home();
                return;
            }
            CancelWalk();
            proximityNotice?.Hide();
            visits.Pause();
            focused = -1;
            spaces.active = id;
            state = boards[id] ??= Starter(id);
            LocalSnapshot.Write(SpaceKey, spaces);
            for (int i = 0; i < BoardState.Slots; i++)
            {
                placements[i]?.Dispose();
                placements[i] = null;
                Panels[i].SelectLayout(Scope(id), Device ? session.Camera.transform : null);
                keepOpen[i] = 0;
                monthOffset[i] = 0;
                pages[i] = 0;
                counting[i] = false;
                if (state.At(i) != null) InstallPlacement(i);
            }
            WatchOtherTimers();
            nextTick = 0;
            RefreshSlots();
            if (Any) ShowCards(); else Home();
            if (automatic) Notice.Show(SpaceName(id), 2.5f);
        }

        private void WatchOtherTimers()
        {
            background.Clear();
            long now = Now;
            foreach (var other in boards)
                if (other != null && other != state)
                    foreach (var card in other.cards)
                        if (card.kind == CardKind.Timer && card.clock.Running && card.clock.SecondsAt(now) > 0)
                            background.Add(card.clock);
        }

        private void TickOtherTimers(long now)
        {
            if (background.Count == 0 || (now >= lastTick && now < nextBackground)) return;
            nextBackground = now + 150;
            for (int i = 0; i < spaces.records.Count; i++)
            {
                var other = boards[i];
                if (other == null || other == state) continue;
                foreach (var card in other.cards)
                    if (background.Contains(card.clock) && card.clock.SecondsAt(now) == 0)
                    {
                        background.Remove(card.clock);
                        session.Notify(SpaceName(i) + " · " + Summary(card));
                    }
            }
        }

        private void TickSpaces()
        {
            if (Time.unscaledTime < nextAreaCheck) return;
            nextAreaCheck = Time.unscaledTime + .15f;
            if (modal || focused >= 0 || walking >= 0 || !CanSwitch ||
                Array.Exists(Panels, p => p.IsVisible && p.InUse))
            {
                visits.Pause();
                return;
            }
            var eye = session.Camera.transform.localPosition;
            for (int i = 0; i < spaces.records.Count; i++)
            {
                var item = spaces.records[i];
                distances[i] = item.linked && item.center.Locate(session.Room, out var point)
                    ? Vector3.Distance(eye, point) : -1;
            }
            int destination = visits.Step(distances, spaces.active, Time.unscaledTime - lastAreaCheck);
            lastAreaCheck = Time.unscaledTime;
            if (destination >= 0) OpenSpace(destination, true);
        }
    }
}
