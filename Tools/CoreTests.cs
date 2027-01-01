using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Orbit.Core;
using Hand = Orbit.Core.PinchPair.Hand;
using Aim = Orbit.Core.PinchPair.Target;
using Phase = Orbit.Core.PinchGesture.Phase;

internal static class CoreTests
{
    private static int passed;

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL " + name);
        Console.WriteLine("PASS " + name);
        passed++;
    }

    private static void Storage(string directory)
    {
        var file = new CodeBuffer(directory);
        Check(file.Dirty && file.Text == CodeBuffer.Sample, "First launch loads unsaved sample");
        file.Text = "class Café {}\n// todo: revise";
        file.Save();
        Check(!file.Dirty && new CodeBuffer(directory).Text == file.Text, "Save and reopen UTF-8");
        file.Text = "";
        file.Save();
        Check(new CodeBuffer(directory).Text == "" && file.Lines == 0, "Replace with blank buffer");
        file.Text = new string('x', CodeBuffer.Limit + 1);
        try { file.Save(); throw new Exception("Oversized write succeeded"); }
        catch (InvalidDataException) { Check(new CodeBuffer(directory).Text == "", "Reject oversized write without data loss"); }
        File.WriteAllText(Path.Combine(directory, CodeBuffer.FileName), file.Text);
        try { new CodeBuffer(directory); throw new Exception("Oversized read succeeded"); }
        catch (InvalidDataException) { Check(true, "Reject oversized read"); }
    }

    private static void Commands()
    {
        var file = new CodeBuffer();
        Check(DemoTools.Reply("Explain", file).Contains("Time.deltaTime"), "Explain starter code");
        file.Text = "first\n// todo: test";
        Check(DemoTools.Command(" CAT Beacon.cs ", file) == file.Text, "Read unsaved edits");
        Check(DemoTools.Command("stats", file) == "2 lines  /  19 chars", "Live stats");
        Check(DemoTools.Command("todo", file).StartsWith("Line 2"), "Locate marker");
        Check(DemoTools.Command("echo Hello", file) == "Hello", "Preserve case");
        Check(DemoTools.Command("clear", file) == "", "Clear shell");
        Check(DemoTools.Command("cat ../.env", file).StartsWith("Unknown"), "No arbitrary paths");
        Check(DemoTools.Command("ls && exit", file).StartsWith("Unknown"), "No command chaining");
        Check(DemoTools.Reply("review", file).Contains("todo: test"), "Review edited file");
        Check(!DemoTools.Reply("explain", file).Contains("Time.deltaTime"), "Avoid stale demo answer");
    }

    private static void HandInteraction()
    {
        var gesture = new PinchGesture();
        Check(gesture.Sample(true, true) == PinchGesture.Phase.Idle, "No grab on initial closed hand");
        Check(gesture.Sample(true, false) == PinchGesture.Phase.Idle, "Open hand arms gesture");
        Check(gesture.Sample(true, true) == PinchGesture.Phase.Begin, "Pinch starts one grab");
        Check(gesture.Sample(true, true) == PinchGesture.Phase.Hold, "Sustained pinch does not retrigger");
        Check(gesture.Sample(false, true) == PinchGesture.Phase.Release, "Lost tracking drops grab");
        Check(gesture.Sample(false, false) == PinchGesture.Phase.Idle, "Tracking loss releases only once");
        Check(gesture.Sample(true, true) == PinchGesture.Phase.Idle, "Reacquisition cannot steal a panel");
        gesture.Sample(true, false);
        Check(gesture.Sample(true, true) == PinchGesture.Phase.Begin, "Fresh pinch after tracking loss");
        Check(gesture.Sample(true, false) == PinchGesture.Phase.Release, "Open fingers end grab");

        var pair = new PinchPair();
        Check(pair.Step(Aim.Control, true, Aim.Missing, false) == Phase.Idle, "Left hand also starts disarmed");
        pair.Step(Aim.Surface, false, Aim.Control, false);
        Check(pair.Hover == Hand.Right, "Aim over a control wins over a blank surface");
        Check(pair.Step(Aim.Surface, true, Aim.Control, false) == Phase.Begin && pair.Owner == Hand.Left,
            "An intentional left pinch takes precedence over right hover");
        Check(pair.Step(Aim.Space, true, Aim.Control, true) == Phase.Hold && pair.Hover == Hand.Left,
            "Second hand cannot steal a grab");
        Check(pair.Step(Aim.Missing, false, Aim.Control, true) == Phase.Release && pair.Cancelled &&
            pair.Owner == Hand.None, "Losing the active hand cancels the gesture");
        Check(pair.Step(Aim.Control, true, Aim.Control, true) == Phase.Idle && pair.Owner == Hand.None,
            "Neither a held pinch nor a reacquired hand triggers a press");
        pair.Step(Aim.Control, false, Aim.Space, false);
        Check(pair.Step(Aim.Control, true, Aim.Control, true) == Phase.Begin && pair.Owner == Hand.Left,
            "Simultaneous pinches keep the previous target");
        Check(pair.Step(Aim.Control, false, Aim.Control, true) == Phase.Release && !pair.Cancelled &&
            pair.Hover == Hand.Left, "Release is delivered to its original hand");
        pair.Step(Aim.Control, false, Aim.Space, false);
        Check(pair.Step(Aim.Control, false, Aim.Space, true) == Phase.Begin && pair.Owner == Hand.Right,
            "Switch hands with a fresh pinch");
        pair.Clear();
        Check(pair.Step(Aim.Control, true, Aim.Control, true) == Phase.Idle && pair.Owner == Hand.None,
            "Changing view cancels both hands until opened");
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        public HttpStatusCode Code = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Check(request.RequestUri.AbsoluteUri == "http://127.0.0.1:11434/api/chat"
                && request.Method == HttpMethod.Post, "Local endpoint and method");
            Check(await request.Content.ReadAsStringAsync() == "{}"
                && request.Content.Headers.ContentType.MediaType == "application/json", "JSON body");
            return new HttpResponseMessage(Code) { Content = new StringContent("reply") };
        }
    }

    private static async Task Transport()
    {
        var handler = new FakeHandler();
        using (var client = new LocalAssistant(handler))
        {
            Check(await client.PostAsync("{}", CancellationToken.None) == "reply", "Transport returns response");
            handler.Code = HttpStatusCode.NotFound;
            try { await client.PostAsync("{}", CancellationToken.None); throw new Exception("Ignored 404"); }
            catch (HttpRequestException) { Check(true, "HTTP error reaches UI boundary"); }
            try { await client.PostAsync("{}", new CancellationToken(true)); throw new Exception("Ignored cancel"); }
            catch (OperationCanceledException) { Check(true, "Cancellation"); }
        }
    }

    private static void Routines()
    {
        var state = new RoutineState();
        Check(state.Valid && state.Current == 0, "Start with a valid routine");
        state.Back();
        state.Advance();
        state.selected = 1;
        Check(state.Current == 0, "Separate progress");
        for (int i = 0; i < state.StepCount; ++i) state.Advance();
        Check(state.Complete, "Finish a routine");
        state.Back();
        Check(state.Current == state.StepCount - 1, "Undo completion");
        state.Advance();
        state.Advance();
        Check(state.Current == 0, "Restart after completion");
        state.selected = 0;
        Check(state.Current == 1, "Resume after switching");
        var a = state.timers[0];
        var b = state.timers[1];
        a.Toggle(100);
        b.Toggle(110);
        a.Toggle(130);
        Check(!a.Running && a.Seconds(210) == 150 && b.Seconds(210) == 500, "Pause only one timer");
        a.Toggle(210);
        Check(a.Seconds(350) == 10 && a.Seconds(420) == 0, "Use deadlines across interruptions");
        a.Toggle(420);
        Check(!a.Running && a.Seconds(420) == 180, "Acknowledge elapsed timer");
        a.Reset(0);
        b.Reset(100);
        Check(a.minutes == 1 && b.minutes == 99 && state.Valid, "Bound timer duration");
        state.progress[1] = -1;
        Check(!state.Valid, "Reject damaged progress");
    }

    private static void EverydayTasks()
    {
        var s = new RoutineState { progress = new[] { 1, 5, 0 } };
        s.timers[1].remaining = 24;
        Check(s.UpgradeFromV1() && s.Current == 1 && s.CheckedCount(1) == 5 && s.timers[1].paused,
            "Migrate version 1 counts, completed lists and paused time");
        s.ToggleStepClock(100);
        var a = s.timers[0];
        var b = s.timers[1];
        Check(a.Seconds(108) == 172 && a.captionEs == "Infusión" && b.Seconds(108) == 24,
            "Timed step starts the suggested clock with a bilingual label");
        s.ToggleStepClock(100);
        Check(!a.Ready && a.paused && a.Seconds(200) == 180, "Pause immediately without freeing the clock");
        s.ToggleStepClock(200);
        s.selected = 2;
        Check(s.ClockForStep() == -1, "Keep running and paused timers across task switches");
        s.ToggleStepClock(222);
        Check(a.Seconds(222) == 158 && b.Seconds(222) == 24, "Protect both clocks when busy");
        b.AddMinute(250);
        Check(b.Seconds(250) == 84 && b.paused, "Extend a paused timer without starting it");
        a.AddMinute(250);
        Check(a.Seconds(250) == 190 && a.minutes == 4, "Extend running deadline");
        Check(a.Seconds(550) == 0 && s.ClockForStep() == -1, "Expired clock awaits acknowledgement");
        a.AddMinute(550);
        Check(a.Seconds(550) == 60, "Extra minute starts from now after expiry");
        a.Toggle(612);
        Check(s.ClockForStep() == 0 && a.Ready && a.source == "", "Use free clock if preferred one is busy");
        s.ToggleStepClock(620);
        Check(a.minutes == 10 && a.Running && a.captionEs == "Ordenar", "Use alternative clock with new label");
        a.Reset(99);
        a.AddMinute(671);
        Check(a.minutes == 99 && s.Valid, "Never exceed 99 minutes");

        s.selected = 0;
        s.Check(3);
        Check(s.Current == 1 && s.PendingFrom(3) == 4 && s.CheckedCount(0) == 2, "Check off items in any order");
        s.Check(1);
        s.Advance();
        Check(s.Current == 4 && !s.Complete, "Skip completed items");
        s.Back();
        Check(s.Current == 3 && !s.Done(3), "Undo preceding check");
        s.RemoveActive();
        Check(s.Count == 3 && !s.Save(s.Active.Draft(true), true), "Keep built-ins immutable");

        var copy = s.Active.Draft(true);
        Check(copy.cover == 1 && copy.Valid, "A new copy inherits its illustration");
        copy.cover = Routine.CoverCount;
        Check(!copy.Valid, "Reject unknown cover references");
        copy.cover = 0;
        Check(s.Save(copy, false) && s.Current == 0 && s.IsPersonal && s.Count == 4 &&
            s.Active.steps[0].text == "Pon una bolsita de té en la taza.", "Copy a template in the chosen language");
        Check(!s.Save(copy, false) && s.Valid, "Reject duplicate identifiers");
        s.Advance();
        var edit = s.Active.Draft(false);
        Array.Reverse(edit.steps);
        Check(s.Save(edit, true) && s.Done(4) && !s.Done(0), "Checked state follows reordered steps");
        var personal = new Routine("new", "Podcast", "", new RoutineStep("Record a clip", minutes: 2));
        Check(s.Save(personal, false) && s.Valid && s.ClockForStep() == 0, "One-step personal timer");
        s.ToggleStepClock(900);
        s.Advance();
        Check(s.Complete && s.ClockForStep() == -1 && a.caption == "Podcast", "Completion keeps attached timer");
        s.selected = 3;
        s.RemoveActive();
        Check(s.Count == 4 && s.CheckedCount(3) == 1 && s.At(3).title == "Podcast" && s.Valid,
            "Removing a list preserves other routines and their progress");
        Check(!s.Save(new Routine("x", " ", "", new RoutineStep("A")), false) &&
            !s.Save(new Routine("x", "Untitled", ""), false) &&
            !s.Save(new Routine("x", "Title", "", new RoutineStep("   ")), false), "Reject empty cards");
        Check(!new RoutineStep(new string('x', Routine.TextLimit + 1)).Valid &&
            !new RoutineStep("X", minutes: 100).Valid, "Bound text and time for personal steps");
        for (int i = 1; i < RoutineState.PersonalLimit; i++) s.Save(s.Active.Draft(false), false);
        Check(!s.CanAdd && !s.Save(s.Active.Draft(false), false) && s.Valid, "Enforce library limit");
        Check(!new RoutineState { progress = new[] { 8, 1, 0 } }.UpgradeFromV1(), "Reject invalid old progress");
    }

    private static void ClockLinks()
    {
        var s = new RoutineState();
        var a = s.timers[0];
        a.preset = 2;
        a.Reset(25);
        s.Advance();
        s.ToggleStepClock(100);
        s.selected = 1;
        Check(s.FindStep(a, out int routine, out int step) && routine == 0 && step == 1
            && s.selected == 1, "Locate a running timer without changing the open list");
        a.AddMinute(110);
        a.Toggle(400);
        Check(a.Ready && a.minutes == 25 && a.preset == 2 && !s.FindStep(a, out _, out _),
            "Acknowledging a step restores the manual label and duration");
        var task = new Routine("morning", "Morning", "", new RoutineStep("Tea", minutes: 3), new RoutineStep("Fruit"));
        s.Save(task, false);
        s.ToggleStepClock(500);
        var edit = task.Draft(false);
        Array.Reverse(edit.steps);
        edit.title = "Breakfast";
        Check(s.Save(edit, true) && s.FindStep(a, out routine, out step) && routine == 3 && step == 1
            && a.caption == "Breakfast" && a.Seconds(530) == 150, "A linked clock follows a renamed and reordered routine");
        s.RemoveActive();
        s.Save(s.Active.Draft(false), false);
        Check(!s.FindStep(a, out _, out _) && a.Seconds(560) == 120,
            "Removing a routine keeps its clock without opening a different list");
        a.Dismiss();
        Check(a.minutes == 25 && a.Ready && s.Valid, "Reset releases the manual preset");
        s.Save(new Routine("tea-2", "Tea", "", new RoutineStep("Rest", minutes: 5)), false);
        s.ToggleStepClock(600);
        s.Save(new Routine("tea-3", "Tea", "", new RoutineStep("Rest"), new RoutineStep("Rest")), true);
        Check(!s.FindStep(a, out _, out _) && a.Running, "An ambiguous edit keeps time without a misleading jump");
        a.source = "tea/8";
        Check(!s.FindStep(a, out _, out _), "Reject a missing step in a stored link");
        a.manualMinutes = -1;
        Check(!s.Valid, "Reject damaged timer settings");
    }

    private static void ExactTimes()
    {
        var clock = new Countdown(3);
        clock.ResetSeconds(0);
        Check(clock.DurationSeconds == 1 && clock.Valid, "Sub-minute duration has a one-second minimum");
        clock.ToggleAt(12875);
        Check(clock.SecondsAt(13000) == 1 && clock.NextChange(13000) == 13875 &&
            clock.SecondsAt(13874) == 1 && clock.SecondsAt(13875) == 0, "One second lasts a full second across UTC boundaries");
        clock.Dismiss();
        clock.ResetSeconds(150);
        clock.ToggleAt(10801);
        clock.ToggleAt(11902);
        Check(clock.Valid && clock.paused && clock.SecondsAt(40000) == 149 && clock.NextChange(40000) == long.MaxValue,
            "Pause keeps a fraction of the current second");
        clock.ToggleAt(40308);
        Check(clock.NextChange(40308) == 41207 && clock.SecondsAt(189206) == 1 &&
            clock.SecondsAt(189207) == 0, "Resuming never adds a partial second");
        clock.AddMinuteAt(190345);
        Check(clock.SecondsAt(250344) == 1 && clock.SecondsAt(250345) == 0 && clock.Valid,
            "Extend an expired timer from the moment of the tap");
        clock.Dismiss();
        Check(clock.Ready && clock.DurationSeconds == 210 && clock.SecondsAt(900001) == 210,
            "Reset retains the selected seconds");
        clock.ResetSeconds(Countdown.MaxSeconds + 55);
        clock.AddMinuteAt(500);
        Check(clock.minutes == 99 && clock.secondsPart == 59 && clock.Valid, "Maximum custom time is 99:59");
        clock.roundingMs = 1000;
        Check(!clock.Valid, "Reject damaged timer fractions");
        clock.Reset(5);
        clock.secondsPart = 60;
        Check(!clock.Valid, "Reject invalid saved seconds");
        clock.Reset(5);
        clock.due = long.MaxValue;
        Check(!clock.Valid, "Reject deadlines outside the date range");
        var ready = new Countdown(1);
        ready.ResetSeconds(5);
        Check(ready.secondsPart == 5 && new QuickCard {kind = CardKind.Timer, clock = ready}.Valid,
            "Short timers belong to the board");
        var daily = new RoutineState();
        daily.timers[0] = ready;
        Check(!daily.Valid, "Routine step timers retain whole-minute rules");
    }

    private static void EverydayBoard()
    {
        var board = new BoardState();
        var note = new QuickCard();
        Check(board.Valid && board.FreeSlot == 1 && board.At(-1) == null, "A fresh board starts in the center");
        Check(!board.Show(note) && !note.SetText("  \t") && !note.SetText(new string('x', 141)), "Reject empty and oversized notes");
        Check(note.SetText("  Llaves\r\ny móvil  ") && note.text == "Llaves y móvil" && board.Show(note) &&
            board.At(1) == note && !board.Show(note), "Save a note once with normalized whitespace");
        Check(!note.SetItem(0, "Test"), "A note cannot acquire checklist rows");

        var list = new QuickCard {kind = CardKind.List};
        Check(list.SetItem(0, "Pan") && list.SetItem(1, "Té") && board.Show(list) && list.slot == 0,
            "The second creation goes on the left");
        list.items[1].done = true;
        Check(list.SetItem(1, "Té verde") && list.Completed == 1 && list.items[1].done &&
            !list.SetItem(1, "") && list.items[1].text == "Té verde", "Editing a row retains its check mark");
        Check(!list.SetItem(4, "Hueco") && !list.SetItem(-1, "Incorrecto") &&
            !list.SetItem(2, new string('i', QuickCard.ItemLength + 1)), "Reject invalid row indices and lengths");
        for (int i = 2; i < QuickCard.ItemLimit; i++) list.SetItem(i, "Entry " + i);
        Check(!list.SetItem(QuickCard.ItemLimit, "Extra") && list.SetItem(0, "Pan integral"),
            "A full list remains editable");

        var timer = new QuickCard {kind = CardKind.Timer};
        Check(timer.SetText("Horno") && board.Show(timer) && board.Valid && board.FreeSlot == -1 &&
            timer.slot == 2, "All three kinds can be placed together");
        var extra = new QuickCard {kind = CardKind.Note, text = "Agua"};
        Check(!board.Show(extra) && board.cards.Count == 3 && extra.slot == -1, "A fourth panel never replaces a visible one");
        timer.clock.Toggle(1000);
        Check(!board.Store(timer) && timer.clock.Seconds(1060) == 240, "An active countdown cannot be put away");
        timer.clock.Toggle(1060);
        Check(board.Store(timer) && !board.Store(timer) && board.Show(extra) && extra.slot == 2 && board.Valid,
            "Put away a paused timer and reuse its free slot for another note");
        Check(board.Store(note) && board.Show(timer) && timer.slot == 1 && timer.clock.paused &&
            timer.clock.Seconds(9000) == 240 && board.cards.Count == 4, "Retrieve a paused clock in another spot");
        timer.clock.Toggle(9000);
        Check(!board.Exchange(timer, note) && timer.slot == 1 && note.slot == -1 && board.Valid,
            "An exchange cannot hide an active countdown");
        Check(!board.Exchange(list, extra) && !board.Exchange(note, list) &&
            !board.Exchange(extra, new QuickCard { text = "Other" }) && !board.Exchange(extra, null) && board.Valid,
            "An exchange needs one visible panel and one saved panel from this board");
        Check(board.Exchange(list, note) && board.At(0) == note && board.cards[0] == list &&
            list.slot == -1 && list.Completed == 1 && board.cards.Count == 4 && board.Valid,
            "Swap a visible checklist for an existing note without losing progress");
        Check(board.Exchange(note, list) && board.At(0) == list && list.items[1].done && board.Valid,
            "Return a checklist to the same slot");
        Check(timer.clock.Seconds(9240) == 0 && !board.Store(timer), "Keep a finished alert visible until dismissed");
        timer.clock.Toggle(9240);
        Check(board.Store(timer) && board.Valid && board.cards[0] == timer, "Most recently put away comes first");

        list.slot = extra.slot;
        Check(!board.Valid, "Detect overlapping saved slots");
        list.slot = 0;
        list.items[0].text = null;
        Check(!board.Valid && list.SetItem(0, "Limón") && board.Valid, "Detect a damaged checklist");
        var singles = new BoardState();
        for (int i = 0; i < BoardState.Capacity; i++)
        {
            var next = new QuickCard { text = "Note " + i };
            singles.Show(next);
            singles.Store(next);
        }
        Check(!singles.Show(new QuickCard { text = "Extra" }) && singles.Show(singles.cards[0]) &&
            singles.Show(singles.cards[1]) && singles.Show(singles.cards[2]) && singles.Valid,
            "A full collection still allows three notes of the same kind");
        var stored = singles.cards[25];
        Check(singles.Exchange(singles.At(2), stored) && singles.At(2) == stored &&
            singles.cards.Count == BoardState.Capacity && singles.Valid, "Swap at full capacity");
    }

    private static void Proximity()
    {
        var gate = new ArrivalGate();
        int events = 0;
        void Wait(float distance, int samples = 6, bool valid = true)
        {
            for (int i = 0; i < samples; i++)
                if (gate.Sample(valid, distance, 2, .1f)) events++;
        }
        Wait(1);
        Check(!gate.Outside && events == 0, "Opening beside a reminder stays quiet");
        Wait(2.2f);
        Check(!gate.Outside, "The outer radius filters drift");
        Wait(2.7f, 4);
        Wait(1);
        Check(!gate.Outside && events == 0, "A moment outside cannot rearm the alert");
        Wait(3);
        Check(gate.Outside, "Leaving folds a distant panel");
        Wait(1, 2);
        Wait(1, 8, false);
        Wait(float.NaN);
        Wait(1, 2);
        Check(gate.Outside && events == 0, "Untracked samples interrupt the approach");
        Wait(1);
        Wait(1, 6, false);
        Wait(1);
        Check(events == 1 && !gate.Outside, "One arrival even after tracking is reacquired");
        Wait(3);
        Check(!gate.Sample(true, 1, 2, 60), "Resuming is not a long dwell");
        Wait(1);
        Check(events == 2, "Walking back after leaving triggers a second arrival");
        gate.Reset();
        Wait(0, 7, false);
        Check(!gate.Outside && events == 2, "An unresolved reference never triggers a reminder");
    }

    private static void Guidance()
    {
        var right = new Bearing(1, 0, 1);
        Check(right.Degrees == 0 && !right.Centered && !right.Behind, "A rightward mark points right");
        Check(new Bearing(0, 1, 2).Degrees == -90 && new Bearing(0, -1, 2).Degrees == 90,
            "Vertical guide arrows use screen orientation");
        Check(new Bearing(-1, 0, -3).Degrees == 180 && new Bearing(1, 0, -3).Degrees == 0,
            "Marks behind the user indicate a turn on the correct side");
        Check(new Bearing(.03f, 0, 1.4f).Centered && !new Bearing(0, 0, -1).Centered, "Point forward only inside the aim cone");
        Check(new Bearing(0, .3f, .4f).Arrived && !new Bearing(0, .3f, .5f).Arrived,
            "Arrival accounts for height as well as horizontal distance");
    }

    private static void Spaces()
    {
        var gate = new SpaceVisits();
        int Walk(int samples, float kitchen, float desk, int current = 0)
        {
            int visited = -1;
            for (int i = 0; i < samples; i++)
            {
                int next = gate.Step(new[] {-1f, kitchen, desk}, current, .2f);
                if (next != -1) visited = next;
            }
            return visited;
        }
        Check(Walk(8, .8f, 4) == -1, "Do not switch on startup inside a space");
        Walk(1, 3, 5);
        Check(Walk(2, 1, 3) == -1, "Walking past cannot switch the board");
        gate.Pause();
        Check(Walk(3, 1, 3) == -1, "Opening a menu interrupts a pending visit");
        Check(Walk(3, 1, 3) == 1, "Activate the space on a sustained visit");
        Check(Walk(7, -1, 3) == -1 && Walk(7, .8f, 4) == -1,
            "Tracking loss does not cancel a manual override");
        Walk(1, 4, 4);
        Check(Walk(6, 1, .6f) == 2 && Walk(10, .6f, .8f, 2) == -1, "Nearby spaces cannot oscillate");
        Walk(1, 4, 4);
        Check(Walk(7, float.NaN, -1) == -1 && Walk(6, .9f, 3) == 1, "Ignore invalid positions and rearm after leaving");
    }

    private static void VoiceNotes(string directory)
    {
        bool Rejects(Action action)
        {
            try { action(); return false; }
            catch (InvalidDataException) { return true; }
        }
        var stereo = new float[16000];
        for (int i = 0; i < stereo.Length; i += 2)
        {
            stereo[i] = .25f;
            stereo[i + 1] = .75f;
        }
        stereo[0] = float.NaN;
        stereo[1] = -4;
        var wave = VoiceWave.Capture(8000, 2, stereo);
        var bytes = wave.Encode();
        Check(wave.Seconds == 1 && wave.Samples[0] == -.5f && wave.Peaks(8)[7] == .5f,
            "Downmix the recorded frames and sanitize microphone spikes");
        Check(Rejects(() => VoiceWave.Capture(8000, 1, new float[1999])) &&
            Rejects(() => VoiceWave.Capture(8000, 1, new float[240001])) &&
            Rejects(() => VoiceWave.Capture(8000, 0, stereo)), "Enforce recording length and channel limits");
        string id = LocalMedia.Write(directory, bytes, true);
        try
        {
            var decoded = VoiceWave.Decode(LocalMedia.Read(directory, id, true, VoiceWave.MaxBytes));
            Check(decoded.Frequency == 8000 && decoded.Samples.Length == 8000 &&
                Math.Abs(decoded.Samples[1] - .5f) < .00004f, "Reopen the saved 16-bit mono audio");
            Check(Rejects(() => LocalMedia.Read(directory, id, true, 44)) &&
                Rejects(() => LocalMedia.Remove(directory, "../outside", true)), "Bound file reads and reject non-identifiers");
            var memo = new QuickCard {kind = CardKind.Voice, media = id};
            var board = new BoardState();
            for (int i = 0; i < BoardState.Slots; ++i) board.Show(new QuickCard {text = "Existing " + i});
            Check(board.Keep(memo) && !board.Keep(memo) && board.Exchange(board.At(1), memo) && board.Valid,
                "A saved voice note can replace a free-standing panel without losing it");
            Check(!new QuickCard {kind = CardKind.Voice}.Valid && !new QuickCard {text = "Note", media = id}.Valid,
                "Only a media panel can own a local file");
            bytes[34] = 8;
            Check(Rejects(() => VoiceWave.Decode(bytes)) && Rejects(() => VoiceWave.Decode(new byte[8])),
                "Reject truncated files and unknown audio formats");
        }
        finally
        {
            LocalMedia.Remove(directory, id, true);
            Directory.Delete(Path.Combine(directory, "OrbitMedia"));
        }
    }

    private static void DailyWidgets()
    {
        var day = new DateTime(2028, 2, 29, 23, 59, 57);
        var next = day.AddSeconds(3);
        var habit = new QuickCard {kind = CardKind.Habit};
        DayBook.CheckIn(habit, day.AddDays(-1));
        DayBook.CheckIn(habit, day);
        Check(DayBook.Streak(habit, next) == 2 && DayBook.Streak(habit, next.AddDays(1)) == 0,
            "Keep the streak through today and reset after a missed day");
        DayBook.CheckIn(habit, next);
        Check(habit.Valid && DayBook.Streak(habit, next) == 3 && DayBook.Streak(habit, day) == 2,
            "Count local dates across leap day and ignore future entries");
        DayBook.CheckIn(habit, next.AddHours(19));
        Check(habit.dates.Count == 2 && DayBook.At(habit, next) == null, "Undo the current daily check-in");
        var calendar = new QuickCard {kind = CardKind.Calendar};
        Check(DayBook.SetPlan(calendar, next, "  Meet  ") && DayBook.SetPlan(calendar, day, "Coffee") &&
            DayBook.At(calendar, next).note == "Meet" && calendar.Valid, "Insert and trim plans in date order");
        Check(DayBook.SetPlan(calendar, day.Date, "Lunch") && calendar.dates.Count == 2 &&
            DayBook.SetPlan(calendar, day, "") && DayBook.At(calendar, day) == null,
            "Edit and clear one planned date without changing another");
        calendar.dates.Add(calendar.dates[0]);
        Check(!calendar.Valid && !DayBook.SetPlan(habit, day, "Calendar"), "Reject duplicate or unrelated dated content");
        var clock = new QuickCard {kind = CardKind.Time, alarm = 1};
        Check(!DayBook.Ring(clock, next), "Stored clocks cannot ring");
        clock.slot = 0;
        Check(!DayBook.Ring(clock, day) && DayBook.Ring(clock, next) &&
            !DayBook.Ring(clock, next.AddSeconds(57)) && DayBook.Ring(clock, next.AddDays(1)) && clock.Valid,
            "Ring once at local midnight and rearm on the next day");
        clock.alarm = 1441;
        Check(!clock.Valid && !new QuickCard {kind = CardKind.Timer, palette = -1}.Valid,
            "Reject invalid alarm and dial settings");
    }

    private static void Photos()
    {
        bool Rejects(byte[] bytes)
        {
            try { PhotoInfo.Inspect(bytes); return false; }
            catch (InvalidDataException) { return true; }
        }
        byte[] png = {137,80,78,71,13,10,26,10, 0,0,0,13, 73,72,68,82, 0,0,6,0, 0,0,4,0};
        var shape = PhotoInfo.Inspect(png);
        Check(shape.Png && shape.Width == 1536 && shape.Height == 1024, "Read PNG dimensions before decoding");
        png[18] = 33;
        Check(Rejects(png) && Rejects(new byte[4]) && Rejects(new byte[64]), "Bound photo dimensions and formats");
        byte[] jpeg = {255,216, 255,225,0,34, 69,120,105,102,0,0, 73,73,42,0,8,0,0,0,
            1,0, 18,1,3,0,1,0,0,0,6,0,0,0, 0,0,0,0, 255,192,0,11,8,0,2,0,3,1,1,17,0};
        shape = PhotoInfo.Inspect(jpeg);
        Check(!shape.Png && shape.Width == 3 && shape.Height == 2 && shape.Orientation == 6 &&
            shape.RotatedIndex(0,0,3,2) == 4 && shape.RotatedIndex(2,1,3,2) == 1, "Read phone orientation and rotate clockwise");
        for (byte orientation = 1; orientation <= 8; ++orientation)
        {
            jpeg[30] = orientation;
            var frame = PhotoInfo.Inspect(jpeg);
            var positions = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 6; i++)
            {
                int index = frame.RotatedIndex(i % 3, i / 3, 3, 2);
                if (index >= 0 && index < 6) positions.Add(index);
            }
            if (positions.Count != 6 || frame.Orientation != orientation)
                throw new Exception("Invalid rotation " + orientation);
        }
        Check(true, "All eight EXIF orientations preserve every pixel of a non-square image");
        jpeg[5] = 200;
        Check(Rejects(jpeg), "Reject a JPEG marker that runs past the input");
    }

    private static void Ambient()
    {
        var gate = new AttentionGate();
        bool Look(int frames, float dot = -1f, bool pointing = false, bool busy = false)
        {
            for (int i = 0; i < frames; ++i) gate.Step(busy, pointing, dot, .1f);
            return gate.Folded;
        }
        Check(!Look(39) && Look(3), "Ambient panels fold after four idle seconds");
        Check(Look(2, 1) && Look(3, .97f) && Look(2, 1) && !Look(2, 1), "Require sustained head attention");
        Check(!Look(60, .97f) && Look(44, .9f), "Head jitter near a panel does not close it");
        Check(!Look(5, pointing: true) && !Look(36) && Look(6), "Hand or mouse hover opens and resets the delay");
        Check(!Look(45, busy: true), "Grabs, playback and timer alerts keep a panel open");
        Check(!gate.Step(false, false, float.NaN, 90), "Skip a frame stall after resume");
    }

    public static int Main()
    {
        string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
        try
        {
            Storage(directory);
            Commands();
            HandInteraction();
            Routines();
            EverydayTasks();
            ClockLinks();
            EverydayBoard();
            Proximity();
            Guidance();
            Spaces();
            VoiceNotes(directory);
            DailyWidgets();
            Photos();
            Ambient();
            ExactTimes();
            Transport().GetAwaiter().GetResult();
            Console.WriteLine($"{passed} checks passed");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally
        {
            File.Delete(Path.Combine(directory, CodeBuffer.FileName));
            File.Delete(Path.Combine(directory, CodeBuffer.FileName + ".tmp"));
            Directory.Delete(directory);
        }
    }
}
