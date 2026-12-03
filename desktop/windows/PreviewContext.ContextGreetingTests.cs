using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestContextGreetings(string output, Action<bool, string> check)
    {
        const string zh = "zh-CN", tw = "zh-TW", en = "en";
        const ContextGreetings.Kind calendar = ContextGreetings.Kind.Calendar, night = ContextGreetings.Kind.Night;
        static DateTime At(int year, int month, int day, int hour = 14, int minute = 0) => new(year, month, day, hour, minute, 0);
        var termDay = At(2026, 4, 5);
        var termKey = DateOnly.FromDateTime(termDay);
        var spring = At(2026, 2, 17);
        check(ContextGreetings.CalendarLine(spring.AddDays(-1), zh)?.Contains("除夕") == true &&
            ContextGreetings.CalendarLine(spring, tw)?.Contains("春節") == true &&
            ContextGreetings.CalendarLine(spring, en) is null, "Short lunar year end and new year are two correct days and only greet Chinese locales.");
        check(ContextGreetings.CalendarLine(At(2009, 5, 28), zh)?.Contains("端午") == true &&
            ContextGreetings.CalendarLine(At(2009, 6, 27), zh)?.Contains("端午") != true, "The same lunar date in a leap month does not repeat Dragon Boat Festival.");
        var termLine = ContextGreetings.CalendarLine(termDay, zh);
        check(termLine is not null && termLine.Split("清明").Length == 2 && ContextGreetings.CalendarLine(termDay, en) is null,
            "Qingming is one bubble, and English does not get the Chinese solar terms.");
        var october = ContextGreetings.CalendarLine(At(2020, 10, 1), zh);
        check(october?.Contains("国庆节、中秋节") == true, "Two festivals on the same day share one line.");
        check(ContextGreetings.CalendarLine(At(2026, 12, 25), zh)?.Contains("圣诞节") == true &&
            ContextGreetings.CalendarLine(At(2026, 12, 25), tw)?.Contains("聖誕節") == true &&
            ContextGreetings.CalendarLine(At(2026, 12, 25), en)?.Contains("Christmas") == true &&
            ContextGreetings.CalendarLine(At(2026, 12, 25, 23), en) is null, "Western holidays are localized and only presented during the day.");
        var expectedTerms = "小寒 大寒 立春 雨水 惊蛰 春分 清明 谷雨 立夏 小满 芒种 夏至 小暑 大暑 立秋 处暑 白露 秋分 寒露 霜降 立冬 小雪 大雪 冬至".Split(' ');
        var yearLines = Enumerable.Range(0, 365).Select(n => ContextGreetings.CalendarLine(At(2026, 1, 1).AddDays(n), zh)).OfType<string>().ToArray();
        check(expectedTerms.All(term => yearLines.Count(line => line.Contains(term, StringComparison.Ordinal)) == 1),
            "All 24 terms greet exactly once in a complete standard Chinese calendar year.");
        check(ContextGreetings.CalendarLine(At(2026, 12, 22), zh)?.Contains("冬至") == true, "Winter Solstice matches the reference date.");

        var nightStart = At(2026, 4, 5, 23);
        check(ContextGreetings.NightOf(nightStart.AddMinutes(-1)) is null && ContextGreetings.NightOf(nightStart) == termKey &&
            ContextGreetings.NightOf(nightStart.AddHours(1)) == termKey && ContextGreetings.NightOf(nightStart.AddMinutes(359)) == termKey &&
            ContextGreetings.NightOf(nightStart.AddHours(6)) is null && ContextGreetings.NightOf(nightStart.AddDays(1)) != termKey,
            "A night spans midnight and stops at 05:00.");
        check(DesktopActivity.Recent(30, uint.MaxValue - 10) && !DesktopActivity.Recent(120_000, 0) &&
            !DesktopActivity.Recent(0, 1), "Last input uses an unsigned elapsed time with a strict two-minute boundary.");

        var suite = Path.Combine(output, "context-greetings");
        Directory.CreateDirectory(suite);
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var save = SaveFile.Defaults();
        foreach (var p in save["profiles"]!.AsArray()) p!.AsObject().Remove("welcomePending");
        save[CompanionCalendar.LastWeekday] = "2030-01-01";
        save["greetings"] = new JsonObject { ["evening"] = "2030-01-01" };
        save["profiles"]![0]!["nickname"] = "Dot";
        save["collection"]!.AsArray().Add(new JsonObject { ["kind"] = "button", ["count"] = 2 });
        storage.Write(save);
        using (var context = new PreviewContext(storage, suite, []))
        {
            try
            {
                context.timer.Stop();
                context.returnPending = false;
                var local = termDay;
                context.localClock = () => local;
                var wasRecentlyActive = false;
                var probes = 0;
                context.recentDesktopActivity = () => { probes++; return wasRecentlyActive; };
                foreach (var bird in context.birds) Place(bird, bird.Motion.Position);
                Step(10);
                check(!context.birds.Any(b => b.Speaking) && probes == 0, "Unchanged save has neither feature opted in.");
                context.Settings[ContextGreetings.CalendarEnabled] = true;
                context.Settings["bubbles"] = false;
                Step(2);
                check(!context.birds.Any(b => b.Speaking), "Opted-in calendar also respects the master bubble switch.");
                context.Settings["bubbles"] = true;
                Step(2);
                var speaker = context.birds.Single(b => b.Speaking);
                check(speaker.CurrentSpeech?.Contains("清明") == true && !ContextGreetings.Seen(storage.Load(), calendar, termKey),
                    "Only the chosen bird starts the holiday line and queuing it does not write greeting history.");
                speaker.ClearSpeech();
                Step(31);
                Present(calendar);
                check(ContextGreetings.Seen(storage.Load(), calendar, termKey) && storage.Load()["bubbleGuide"] is null,
                    "Presentation saves the single date without collecting the line in the bubble guide.");

                local = nightStart;
                Step(31);
                check(probes == 0, "A disabled late-night preference never asks Windows about input.");
                context.Settings[ContextGreetings.NightEnabled] = true;
                Step(2);
                check(probes == 1 && !context.birds.Any(b => b.Speaking), "The bird stays quiet when the user is inactive or the desktop is locked.");
                wasRecentlyActive = true;
                foreach (var bird in context.birds) bird.Motion.TaskPose("eat", 2);
                Step(20);
                check(probes == 1 && !context.birds.Any(b => b.Speaking), "Busy birds neither probe nor interrupt their activity.");
                foreach (var bird in context.birds) Place(bird, bird.Motion.Position);
                Step(2);
                check(probes == 2 && context.birds.Single(b => b.Speaking).CurrentSpeech?.Contains("我陪你") == true,
                    "A recently active desktop can receive one gentle check-in.");
                Present(night);
                local = nightStart.AddHours(2);
                Step(31);
                check(probes == 2 && !context.birds.Any(b => b.Speaking), "Passing midnight does not repeat the check-in.");
            }
            finally { context.ExitThread(); }

            void Step(double amount) { context.activeTime += amount; context.AdvanceCompany(1); }
            void Present(ContextGreetings.Kind kind)
            {
                var bird = context.birds.Single(b => b.InSpeechChannel(ContextGreetings.Channel(kind)));
                bird.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                bird.ClearSpeech();
            }
        }

        var reloaded = storage.Load();
        check(ContextGreetings.Seen(reloaded, night, DateOnly.FromDateTime(nightStart)) &&
            !ContextGreetings.Seen(reloaded, night, DateOnly.FromDateTime(nightStart.AddDays(1))) &&
            SaveFile.Read(reloaded["profiles"]![0], "nickname", "") == "Dot" && reloaded["collection"]!.AsArray().Count == 1,
            "Restart retains consent, greeting history, individual nicknames and prior progress.");
        using var restart = new PreviewContext(storage, suite, []);
        try
        {
            restart.timer.Stop();
            restart.returnPending = false;
            restart.localClock = () => nightStart.AddHours(2);
            restart.recentDesktopActivity = () => throw new InvalidOperationException("An already delivered night should not sample input.");
            foreach (var bird in restart.birds) Place(bird, bird.Motion.Position);
            restart.activeTime = 10;
            restart.AdvanceCompany(1);
            check(!restart.birds.Any(b => b.Speaking), "Restarting within the same night does not show a second bubble.");
        }
        finally { restart.ExitThread(); }
    }
}
