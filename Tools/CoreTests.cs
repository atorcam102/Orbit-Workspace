using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Orbit.Core;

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
        for (int i = 0; i < RoutineState.Steps; ++i) state.Advance();
        Check(state.Complete, "Finish a routine");
        state.Back();
        Check(state.Current == RoutineState.Steps - 1, "Undo completion");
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

    public static int Main()
    {
        string directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
        try
        {
            Storage(directory);
            Commands();
            HandInteraction();
            Routines();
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
