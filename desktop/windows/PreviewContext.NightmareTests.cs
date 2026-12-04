using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestNightmareMorning(string output, Action<bool, string> check)
    {
        const ContextGreetings.Kind nightmare = ContextGreetings.Kind.Nightmare;
        var channel = ContextGreetings.Channel(nightmare);
        var suite = Path.Combine(output, "nightmare-morning");
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var atSeven = new DateTime(2026, 12, 4, 7, 0, 0);
        var day = DateOnly.FromDateTime(atSeven);
        var save = SaveFile.Defaults();
        save["settings"]![AmbientBubbles.Setting] = "off";
        save[CompanionCalendar.LastWeekday] = "2030-01-01";
        save["greetings"] = new JsonObject { ["morning"] = "2030-01-01", ["midday"] = "2030-01-01" };
        foreach (var p in save["profiles"]!.AsArray())
        {
            p!.AsObject().Remove("welcomePending");
            p[CompanionCalendar.Joined] = CompanionCalendar.Key(day.AddDays(-6));
        }
        save["profiles"]![0]![channel] = CompanionCalendar.Key(day.AddDays(-8));
        storage.Write(save);
        var local = atSeven;
        using (var context = new PreviewContext(storage, suite, []))
        {
            try
            {
                Ready(context);
                var heron = context.birds.Single(b => b.Motion.Species == "heron");
                var crow = context.birds.Single(b => b.Motion.Species == "crow");
                check(!context.TryContextGreeting(local), "On companion day seven, neither bird can start the story.");
                foreach (var m in context.motions) m.Profile[CompanionCalendar.Joined] = CompanionCalendar.Key(day.AddDays(-7));
                check(!context.TryContextGreeting(atSeven.AddSeconds(-1)) && !context.TryContextGreeting(atSeven.AddHours(5)),
                    "Day eight is still too early at 06:59:59 and too late at 12:00.");
                context.Settings["bubbles"] = false;
                check(!context.TryContextGreeting(local), "The master switch turns off the nightmare greeting.");
                context.Settings["bubbles"] = true;
                context.AdvanceCompany(1);
                check(heron.InSpeechChannel(channel) && !crow.Speaking && heron.CurrentSpeech?.Contains("抓小鱼") == true,
                    "Day eight at 07:00 starts with a bird that hasn't spoken, even with ambient bubbles Off.");
                context.CancelStories();
                check(!ContextGreetings.Seen(storage.Load(), nightmare, day) && !heron.Speaking && ContextGreetings.LastNightmare(heron.Motion.Profile) is null,
                    "Interrupting before the first paint does not spend the daily or per-bird slot.");
                context.activeTime += 31;
                heron.Render(10);
                context.AdvanceCompany(1);
                heron.PresentSpeech(10, []);
                heron.SaveSpeechFrame(Path.Combine(suite, "nightmare-live-window.png"));
                var after = storage.Load();
                check(ContextGreetings.Seen(after, nightmare, day) && SaveFile.Read(after["profiles"]![1], channel, "") == CompanionCalendar.Key(day) &&
                    SaveFile.Read(after["profiles"]![0], channel, "") == CompanionCalendar.Key(day.AddDays(-8)),
                    "Painting the queued greeting records the date for both the whole flock and its speaker.");
                heron.Render(27.99);
                check(heron.Speaking, "One bubble stays up for almost 18 seconds.");
                heron.Render(28.01);
                check(!heron.Speaking, "The bubble expires after 18 seconds.");
                check(!context.TryContextGreeting(local), "A second bird cannot retell it on the same morning.");
            }
            finally { context.ExitThread(); }
        }
        using (var context = new PreviewContext(storage, suite, []))
        {
            try
            {
                Ready(context);
                var crow = context.birds.Single(b => b.Motion.Species == "crow");
                var heron = context.birds.Single(b => b.Motion.Species == "heron");
                check(!context.TryContextGreeting(local), "The same morning remains spent after reopening the profile.");
                local = atSeven.AddDays(1);
                check(context.TryContextGreeting(local) && crow.InSpeechChannel(channel),
                    "On a later morning, the longest-waiting eligible bird speaks.");
                crow.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                context.InteractClick(heron, realClick: false);
                check(!crow.Speaking && ContextGreetings.Seen(storage.Load(), nightmare, day.AddDays(1)),
                    "A direct interaction with another bird closes a painted story without undoing its record.");
                foreach (var bird in context.birds) Place(bird, bird.Motion.Position);
                context.activeTime += 35;
                local = atSeven.AddDays(6);
                check(!context.TryContextGreeting(local), "Six local calendar days later, each bird is still on cooldown.");
                local = atSeven.AddDays(7).AddHours(4).AddMinutes(59).AddSeconds(59);
                check(context.TryContextGreeting(local) && heron.InSpeechChannel(channel) && !crow.Speaking,
                    "Exactly seven local calendar days later, the eligible bird can start at 11:59:59.");
            }
            finally { context.ExitThread(); }
        }

        var versions = new[] { ("crow", "乌鸦", "翻叶子找亮晶晶"), ("heron", "夜鹭", "抓小鱼"), ("gull", "海鸥", "码头整点薯条"),
            ("dove", "斑鸠", "晒太阳"), ("sparrow", "麻雀", "翻叶子找小米") };
        foreach (var (kind, name, outing) in versions)
            check(ContextGreetings.NightmareLine(kind, "zh-CN") is { } text &&
                text.Contains($"我们是{name}呀") && text.Contains(outing), $"{kind} has its own morning outing.");

        foreach (var (dpi, width) in new[] { (1f, 430), (2f, 460) })
        foreach (var locale in new[] { "zh-CN", "en" })
        {
            var area = new Rectangle(-500, 35, width, 690);
            var line = ContextGreetings.NightmareLine("gull", locale);
            int pad = (int)(15 * dpi), tail = (int)(9 * dpi);
            using var font = new Font("Microsoft YaHei UI", 14.5f * dpi, GraphicsUnit.Pixel);
            var layout = SpeechBubble.FitWrapped(line, font, area.Size, pad, tail, dpi);
            var shortLayout = SpeechBubble.FitLine("Hi!", font, area.Size, pad, tail, dpi);
            using var bubble = new SpeechBubble(line, dpi, large: true, top: false, wrapped: true);
            var bounds = bubble.Present(new Point(area.Left + 3, area.Top + 4), area, []);
            bubble.SaveFrame(Path.Combine(suite, $"nightmare-{locale}-{dpi * 100:0}.png"));
            check(layout.Text == line && layout.Size.Height >= shortLayout.Size.Height + (int)font.GetHeight(),
                $"The {locale} story wraps at {dpi:P0} without clipping (long {layout.Size}, short {shortLayout.Size}).");
            check(area.Contains(bounds) && bounds.Size == layout.Size,
                $"The painted {locale} story stays within the scaled desktop bounds.");
        }

        void Ready(PreviewContext context)
        {
            context.timer.Stop();
            context.returnPending = false;
            context.localClock = () => local;
            context.activeTime = 10;
            foreach (var bird in context.birds) Place(bird, bird.Motion.Position);
        }
    }
}
