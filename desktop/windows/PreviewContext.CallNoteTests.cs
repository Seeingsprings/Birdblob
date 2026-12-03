namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestCallNotes(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "call-notes");
        Directory.CreateDirectory(suite);
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var data = SaveFile.Defaults();
        data["settings"]!["muted"] = true;
        data["settings"]!["bubbles"] = false;
        storage.Write(data);
        using var context = new PreviewContext(storage, suite, ["--birds=5"]);
        try
        {
            context.timer.Stop();
            foreach (var bird in context.birds)
            foreach (var automatic in new[] { false, true })
            {
                Place(bird, bird.Motion.Position);
                context.CallBird(bird, automatic);
                bird.Render(context.clock.Elapsed.TotalSeconds);
                check(!bird.CallNoteVisible, "Queuing a call does not show its note early.");
                if (bird.Motion.Species == "dove") context.AdvanceVoices();
                else for (var i = 0; i < 5; i++) bird.Motion.Tick(FrameStep, autonomous: false);
                bird.Render(context.clock.Elapsed.TotalSeconds);
                check(bird.CallNoteVisible && context.birds.Count(b => b.CallNoteVisible) == 1,
                    $"{bird.Motion.Species} {(automatic ? "automatic" : "manual")} call shows a local note even with audio and bubbles off.");
                bird.Render(context.clock.Elapsed.TotalSeconds + CallNoteWindow.Duration);
                check(!bird.CallNoteVisible, "A finished note disappears even if the underlying sprite is still.");
                context.StopVoice(bird);
            }

            var crow = context.birds[0];
            Place(crow, crow.Motion.Position);
            context.ClickBird(crow);
            crow.Render(context.clock.Elapsed.TotalSeconds);
            check(crow.CallNoteVisible, "A clicked crow also emits a note.");
            context.HideBirds();
            context.ShowBirds();
            check(!crow.CallNoteVisible, "Hiding and restoring the birds clears transient notes.");
            context.Settings["callNotes"] = false;
            context.Play(crow, "call");
            crow.Render(context.clock.Elapsed.TotalSeconds);
            check(!crow.CallNoteVisible, "The note switch leaves the existing call path visually quiet.");

            var dove = context.birds.Single(b => b.Motion.Species == "dove");
            context.Settings["callNotes"] = true;
            Place(dove, dove.Motion.Position);
            context.ClickBird(dove);
            context.activeTime += .2;
            context.ClickBird(dove);
            context.activeTime += .71;
            context.AdvanceVoices();
            dove.Render(context.clock.Elapsed.TotalSeconds);
            check(dove.CallNoteVisible && context.coo?.Echo == true, "The dove's click echo begins with a visual note.");
            dove.ClearCallNote();
            context.activeTime += .21;
            context.AdvanceVoices();
            dove.Render(context.clock.Elapsed.TotalSeconds);
            check(dove.CallNoteVisible, "A later beat emits its own note.");
        }
        finally { context.ExitThread(); }
    }
}
