namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestShineStory(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "shiny-story");
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var data = SaveFile.Defaults();
        data["settings"]![AmbientBubbles.Setting] = "off";
        foreach (var p in data["profiles"]!.AsArray()) p!.AsObject().Remove("welcomePending");
        storage.Write(data);
        using var context = new PreviewContext(storage, suite, []);
        try
        {
            context.timer.Stop();
            context.returnPending = false;
            var crow = context.birds.Single(b => b.Motion.Species == "crow");
            var heron = context.birds.Single(b => b.Motion.Species == "heron");
            const string drama = "crow/shiny_drama/1", delight = "crow/shiny_delight/1";
            var heard = new List<string>();
            crow.SpeechPresented += (_, id) => heard.Add(id);
            var time = 10d;
            var perch = crow.Motion.Position;
            crow.Render(time);
            check(!crow.Speaking && context.items.Drops.Count == 0, "The shiny story does not start as idle dialogue.");
            context.DropNear(crow, "coin");
            check(crow.CurrentSpeech == "黑暗、死亡、厄运的象征……" && crow.Motion.State == "shiny_notice" && heard.Count == 0,
                "A real, user-dropped shiny queues the first line even with idle chat Off.");
            Advance(3, renderSpeech: false);
            check(!crow.HasPresented(ShineStory) && !context.bubbleProgress.Heard("crow", delight),
                "An unpainted first line cannot reveal or play the second.");
            context.items.Reset();
            Place(crow, perch);

            context.DropNear(crow, "coin");
            crow.PresentSpeech(time, []);
            check(heard.SequenceEqual([drama]) && context.bubbleProgress.Heard("crow", drama),
                "The first line unlocks on presentation.");
            context.InteractClick(heron, realClick: false);
            Advance(3, renderSpeech: true);
            check(heard.SequenceEqual([drama]) && !crow.Speaking && !context.bubbleProgress.Heard("crow", delight),
                "An interruption between the beats never replays the punchline.");
            context.items.Reset();
            Place(crow, perch);

            context.DropNear(crow, "coin");
            crow.PresentSpeech(time, []);
            Advance(3, renderSpeech: true);
            check(crow.CurrentSpeech == "哇！亮晶晶的东西！" && heard.SequenceEqual([drama, drama, delight]) &&
                context.bubbleProgress.Heard("crow", delight),
                "An uninterrupted discovery plays both lines in order and collects the punchline.");

            void Advance(double seconds, bool renderSpeech)
            {
                for (var i = 0; i < seconds * 30; i++)
                {
                    context.activeTime += FrameStep;
                    time += FrameStep;
                    context.TickMotion(crow);
                    context.items.Advance(context.activeTime, FrameStep, context.motions, DropFrequency.Off, DropFrequency.Off);
                    crow.Render(time);
                    if (renderSpeech) crow.PresentSpeech(time, []);
                }
            }
        }
        finally { context.ExitThread(); }
    }
}
