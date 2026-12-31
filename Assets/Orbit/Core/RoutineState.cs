using System;
using System.Collections.Generic;

namespace Orbit.Core
{
    [Serializable]
    public sealed class RoutineState
    {
        public const int PersonalLimit = 12;
        public int selected;
        // One bit per completed step. A packing list can be checked in any order.
        public int[] progress = new int[RoutineLibrary.Originals.Length];
        public Routine[] personal = Array.Empty<Routine>();
        public Countdown[] timers = { new Countdown(3), new Countdown(10) };
        public bool spanish;
        public bool muted;
        public int environment;

        public int Count => RoutineLibrary.Originals.Length + personal.Length;
        public bool CanAdd => personal.Length < PersonalLimit;
        public bool IsPersonal => selected >= RoutineLibrary.Originals.Length;
        public Routine At(int index) => index < RoutineLibrary.Originals.Length
            ? RoutineLibrary.Originals[index] : personal[index - RoutineLibrary.Originals.Length];
        public Routine Active => At(selected);
        public int StepCount => Active.steps.Length;
        public bool Done(int step) => (progress[selected] & (1 << step)) != 0;

        public int CheckedCount(int index)
        {
            int bits = progress[index], total = 0;
            while (bits > 0) { total += bits & 1; bits >>= 1; }
            return total;
        }

        public int PendingFrom(int start)
        {
            while (start < StepCount && Done(start)) start++;
            return start;
        }

        public int Current => PendingFrom(0);
        public bool Complete => Current == StepCount;
        public void Check(int step)
        {
            if (step >= 0 && step < StepCount) progress[selected] ^= 1 << step;
        }

        public void Advance()
        {
            if (Complete) progress[selected] = 0;
            else Check(Current);
        }

        public void Back()
        {
            if (Current > 0) Check(Current - 1);
        }

        public bool Save(Routine draft, bool replace)
        {
            if (draft == null || !draft.Valid || (replace ? !IsPersonal : !CanAdd)) return false;
            for (int i = 0; i < Count; i++)
                if (draft.id == At(i).id) return false;
            if (replace)
            {
                // Preserve checked steps on reorder. Match duplicate lines at most once.
                int checkedBits = progress[selected], updated = 0;
                for (int i = 0; i < draft.steps.Length; i++)
                    for (int j = 0; j < StepCount; j++)
                        if ((checkedBits & (1 << j)) != 0 && Active.steps[j].text == draft.steps[i].text)
                        {
                            updated |= 1 << i;
                            checkedBits &= ~(1 << j);
                            break;
                        }
                foreach (var timer in timers)
                {
                    if (!FindStep(timer, out int list, out int step) || list != selected) continue;
                    string original = Active.steps[step].text;
                    int match = Array.FindIndex(draft.steps, s => s.text == original);
                    // A duplicate or changed instruction is ambiguous. Keep the countdown
                    // running independently rather than open the wrong item.
                    if (match < 0 || match != Array.FindLastIndex(draft.steps, s => s.text == original)) continue;
                    timer.source = draft.id + "/" + match;
                    timer.caption = draft.Title(false);
                    timer.captionEs = draft.Title(true);
                }
                personal[selected - RoutineLibrary.Originals.Length] = draft;
                progress[selected] = updated;
            }
            else
            {
                Array.Resize(ref personal, personal.Length + 1);
                personal[personal.Length - 1] = draft;
                selected = Count - 1;
                Array.Resize(ref progress, Count);
            }
            return true;
        }

        public void RemoveActive()
        {
            if (!IsPersonal) return;
            int slot = selected - RoutineLibrary.Originals.Length;
            Array.Copy(personal, slot + 1, personal, slot, personal.Length - 1 - slot);
            Array.Copy(progress, selected + 1, progress, selected, Count - selected - 1);
            Array.Resize(ref personal, personal.Length - 1);
            Array.Resize(ref progress, Count);
            selected = 0;
        }

        private string Source => Active.id + "/" + Current;

        // Look up a link by stable ID. A deleted or rewritten list must never redirect
        // a running clock to another routine that happens to occupy its old position.
        public bool FindStep(Countdown timer, out int routine, out int step)
        {
            routine = step = -1;
            if (timer.Ready || string.IsNullOrEmpty(timer.source)) return false;
            int slash = timer.source.LastIndexOf('/');
            if (slash < 1 || !int.TryParse(timer.source.Substring(slash + 1), out int index) || index < 0)
                return false;
            string id = timer.source.Substring(0, slash);
            for (int i = 0; i < Count; ++i)
            {
                if (At(i).id != id || index >= At(i).steps.Length) continue;
                routine = i;
                step = index;
                return true;
            }
            return false;
        }

        // A paused or expired clock still belongs to the user until explicitly reset.
        public int ClockForStep()
        {
            if (Complete || Active.steps[Current].minutes == 0) return -1;
            string key = Source;
            for (int i = 0; i < timers.Length; i++)
                if (!timers[i].Ready && timers[i].source == key) return i;
            int preferred = (Active.id == "tea" && Current == 3) || Active.id == "tidy" ? 1 : 0;
            if (timers[preferred].Ready) return preferred;
            return timers[1 - preferred].Ready ? 1 - preferred : -1;
        }

        public void ToggleStepClock(long now)
        {
            int index = ClockForStep();
            if (index < 0) return;
            var timer = timers[index];
            if (timer.Ready)
            {
                var step = Active.steps[Current];
                int previous = timer.minutes;
                timer.Reset(step.minutes);
                timer.manualMinutes = previous;
                timer.source = Source;
                timer.caption = string.IsNullOrEmpty(step.timerName) ? Active.Title(false) : step.timerName;
                timer.captionEs = string.IsNullOrEmpty(step.timerNameEs) ? Active.Title(true) : step.timerNameEs;
            }
            timer.Toggle(now);
        }

        public bool Valid
        {
            get
            {
                if (personal == null || personal.Length > PersonalLimit || selected < 0 || selected >= Count ||
                    progress == null || progress.Length != Count || environment < 0 || environment > 2 ||
                    timers == null || timers.Length != 2 ||
                    !Array.TrueForAll(timers, t => t != null && t.Valid && t.secondsPart == 0))
                    return false;
                var ids = new HashSet<string>();
                for (int i = 0; i < Count; i++)
                {
                    var r = At(i);
                    if (r == null || !r.Valid || !ids.Add(r.id) || progress[i] < 0 ||
                        progress[i] >= (1 << r.steps.Length)) return false;
                }
                return true;
            }
        }

        // Version 1 stored a count of consecutive completed steps and had no paused flag.
        public bool UpgradeFromV1()
        {
            personal = Array.Empty<Routine>();
            if (progress == null || progress.Length != 3 || timers == null || timers.Length != 2) return false;
            for (int i = 0; i < progress.Length; i++)
            {
                if (progress[i] < 0 || progress[i] > At(i).steps.Length) return false;
                progress[i] = (1 << progress[i]) - 1;
            }
            foreach (var timer in timers)
                if (timer != null) timer.paused = !timer.Running && timer.remaining != timer.minutes * 60;
            return Valid;
        }
    }
}
