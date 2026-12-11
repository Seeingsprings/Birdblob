using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestContextGreetings(string output, Action<bool, string> check)
    {
        const string zh = "zh-CN", en = "en";
        const ContextGreetings.Kind calendar = ContextGreetings.Kind.Calendar, night = ContextGreetings.Kind.Night;
        const CalendarGreetingCategories terms = CalendarGreetingCategories.SolarTerms, mainland = CalendarGreetingCategories.MainlandHolidays,
            western = CalendarGreetingCategories.WesternHolidays, all = CalendarGreetingCategories.All;
        static DateTime At(int year, int month, int day, int hour = 14, int minute = 0) => new(year, month, day, hour, minute, 0);
        var termDay = At(2026, 4, 5);
        var termKey = DateOnly.FromDateTime(termDay);
        var spring = At(2026, 2, 17);
        check(ContextGreetings.CalendarLine(spring.AddDays(-1), zh) == ContextGreetings.CalendarPreviewLine("除夕", zh) &&
            ContextGreetings.CalendarLine(spring, zh) == ContextGreetings.CalendarPreviewLine("春节", zh) &&
            ContextGreetings.CalendarLine(spring, en) is null, "Short lunar year end and new year are two correct days and only greet Chinese locales.");
        check(ContextGreetings.CalendarLine(At(2009, 5, 28), zh) == ContextGreetings.CalendarPreviewLine("端午节", zh) &&
            ContextGreetings.Calendar(At(2009, 6, 27), zh)?.Entries.Any(entry => entry.Id == "dragon-boat") != true,
            "The same lunar date in a leap month does not repeat Dragon Boat Festival.");
        var termLine = ContextGreetings.CalendarLine(termDay, zh);
        check(termLine == "今天是清明。想起谁，就慢慢想吧，我陪你坐一会儿。" && ContextGreetings.CalendarLine(termDay, en) is null,
            "Qingming is one quiet, icon-free bubble, and English does not get the Chinese solar terms.");
        var october = ContextGreetings.CalendarLine(At(2020, 10, 1), zh);
        check(october?.Split('\n').SequenceEqual(new[] { "国庆节", "中秋节" }.Select(name => ContextGreetings.CalendarPreviewLine(name, zh))) == true,
            "Two festivals on the same day preserve both full lines in one bubble.");
        check(ContextGreetings.CalendarLine(At(2026, 12, 25), zh)?.StartsWith("🎄 圣诞节快乐！树顶") == true &&
            ContextGreetings.CalendarLine(At(2026, 12, 25), en)?.StartsWith("🎄 Merry Christmas! That star") == true &&
            ContextGreetings.CalendarLine(At(2026, 10, 31), en)?.StartsWith("🎃 Happy Halloween! No treats?") == true &&
            ContextGreetings.CalendarLine(At(2026, 12, 25, 23), en) is null, "Western holidays are localized and only presented during the day.");
        var expectedTerms = "小寒 大寒 立春 雨水 惊蛰 春分 清明 谷雨 立夏 小满 芒种 夏至 小暑 大暑 立秋 处暑 白露 秋分 寒露 霜降 立冬 小雪 大雪 冬至".Split(' ');
        var guide = ContextGreetings.Guide(zh).ToArray();
        check(guide.Length == 37 && guide.Count(entry => entry.Term) == 24 &&
            guide.Count(entry => entry.Zh == "清明") == 1 && guide.Select(entry => entry.Id).Distinct().Count() == 37 &&
            ContextGreetings.Guide(en).Count() == 4 && guide.Any(entry => entry.Id == "labour-day"),
            "The guide adds Labour Day, keeps all 24 terms, and has one Qingming entry and four English entries.");
        check(guide.Select(entry => entry.Line(zh)).Distinct().Count() == 37 &&
            guide.All(entry => (entry.Icon.Length == 0) == (entry.Id == "qingming")) &&
            guide.All(entry => entry.ChineseLine[..entry.ChineseLine.IndexOfAny(['，', '。', '！', '？'])]
                .Contains(entry.Zh.TrimEnd('节'), StringComparison.Ordinal)),
            "All 37 greetings have their own voice; only Qingming leaves out decoration.");
        var yearTerms = Enumerable.Range(0, 365).SelectMany(n =>
            ContextGreetings.Calendar(At(2026, 1, 1).AddDays(n), zh, terms)?.Entries ?? []).ToArray();
        check(expectedTerms.All(term => yearTerms.Count(entry => entry.Zh == term) == 1),
            "All 24 terms greet exactly once in a complete standard Chinese calendar year.");
        check(ContextGreetings.Calendar(At(2026, 12, 22), zh)?.Entries.Any(entry => entry.Id == "dongzhi") == true,
            "Winter Solstice matches the reference date.");
        string[] On(DateTime time, CalendarGreetingCategories selected, string locale = zh) =>
            ContextGreetings.Calendar(time, locale, selected)?.Entries.Select(entry => entry.Id).ToArray() ?? [];
        foreach (var choice in new[] { terms, mainland, terms | mainland, all })
            check(On(termDay, choice).SequenceEqual(["qingming"]), "Either Chinese category enables one Qingming entry.");
        foreach (var choice in new[] { mainland, western, mainland | western, all })
            check(On(At(2026, 1, 1), choice).SequenceEqual(["new-year"]), "Either holiday category enables one New Year entry.");
        check(On(spring, western | terms).Length == 0 && On(spring, mainland).SequenceEqual(["spring-festival"]) &&
            On(spring, all, en).Length == 0 && On(At(2026, 12, 25), terms | mainland).Length == 0 &&
            On(At(2026, 12, 25), western, en).SequenceEqual(["christmas"]) && On(At(2026, 5, 1), mainland).SequenceEqual(["labour-day"]) &&
            On(At(2026, 5, 1), terms | western).Length == 0 && On(At(2026, 5, 2), mainland).Length == 0,
            "Options filter actual days independently, preserve the English range and match Labour Day itself.");
        foreach (var oldValue in new[] { true, false })
        {
            var legacy = SaveFile.Defaults();
            var settings = legacy["settings"]!.AsObject();
            settings["calendarGreetings"] = oldValue;
            settings["lateNightGreetings"] = false;
            var migrated = SaveFile.Parse(legacy.ToJsonString())["settings"]!.AsObject();
            check(!migrated.ContainsKey("calendarGreetings") && !migrated.ContainsKey("lateNightGreetings") &&
                ContextGreetings.ReadCategories(migrated) == (oldValue ? all : CalendarGreetingCategories.None),
                "The old calendar preference migrates, and the old late-night switch is retired.");
        }
        var explicitNone = new JsonObject { ["calendarGreetingCategories"] = new JsonArray(), ["calendarGreetings"] = true };
        ContextGreetings.MigrateSettings(explicitNone);
        check(ContextGreetings.ReadCategories(explicitNone) == CalendarGreetingCategories.None,
            "An explicit empty selection overrides a leftover opt-in.");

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
        save["settings"]![AmbientBubbles.Setting] = "off";
        save["settings"]!["lateNightGreetings"] = false;
        foreach (var p in save["profiles"]!.AsArray()) p!.AsObject().Remove("welcomePending");
        save[CompanionCalendar.LastWeekday] = "2030-01-01";
        save["greetings"] = new JsonObject { ["evening"] = "2030-01-01" };
        save["profiles"]![0]!["nickname"] = "Dot";
        save["bubbleGuide"] = new JsonObject { ["crow"] = new JsonObject {
            ["heard"] = new JsonArray("crow/click/1"), ["affection"] = true, ["celebrated"] = true } };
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
                check(!context.birds.Any(b => b.Speaking) && probes == 0, "The calendar is opt-in and daytime never probes for late-night activity.");
                ContextGreetings.WriteCategories(context.Settings, mainland);
                context.Settings["bubbles"] = false;
                Step(2);
                check(!context.birds.Any(b => b.Speaking), "Opted-in calendar also respects the master bubble switch.");
                context.Settings["bubbles"] = true;
                local = At(2020, 10, 1);
                var doubleDay = DateOnly.FromDateTime(local);
                Step(2);
                var speaker = context.birds.Single(b => b.Speaking);
                var combined = new[] { "national-day", "mid-autumn" };
                check(speaker.CurrentSpeech == october &&
                    !ContextGreetings.Seen(storage.Load(), calendar, doubleDay) && combined.All(id => !ContextGreetings.Heard(context.data, id)),
                    "Queuing the combined line does not unlock either entry or write the day's greeting.");
                speaker.ClearSpeech();
                Step(31);
                Present(calendar, "double-holiday.png");
                var seen = storage.Load();
                check(ContextGreetings.Seen(seen, calendar, doubleDay) && combined.All(id => ContextGreetings.Heard(seen, id)) &&
                    JsonNode.DeepEquals(seen["bubbleGuide"], save["bubbleGuide"]) && context.bubbleProgress.Affection("crow"),
                    "One presentation saves both holiday entries and doesn't touch a bird's existing guide or affection.");
                context.OpenBirdhouse(bubbles: true);
                var panel = context.bubblePanel!;
                var category = panel.Controls.OfType<ComboBox>().Single(box => box.Items.Contains("节气与节日"));
                category.SelectedIndex = category.Items.IndexOf("节气与节日");
                var entries = panel.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<ListBox>()).Single();
                check(entries.Items.Count == 2 && entries.Items.Cast<object>().All(row => row.ToString()!.Contains("点按重放")),
                    "The shared seasonal category starts with just its two unlocked holidays.");
                var visibility = panel.Controls.OfType<ComboBox>().Single(box => box.Items.Contains("全部台词"));
                visibility.SelectedIndex = 1;
                check(entries.Items.Count == 35 && entries.Items.Cast<object>().All(row => !row.ToString()!.Contains("点按重放")),
                    "The unheard seasonal list contains the remaining hints without replay.");
                visibility.SelectedIndex = 2;
                var christmas = ContextGreetings.CalendarPreviewLine("圣诞节", zh);
                check(entries.Items.Count == 37 && entries.Items.Cast<object>().Any(row => row.ToString()!.StartsWith(christmas)),
                    "All lines exposes the full text of unheard seasonal greetings.");
                check(context.ReplayBubble(ContextGreetings.GuideKey, "christmas", preview: true) is null &&
                    context.birds.Single(b => b.Speaking).CurrentSpeech == christmas,
                    "An unheard seasonal line can be previewed.");
                var preview = context.birds.Single(b => b.Speaking);
                preview.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                preview.ClearSpeech();
                check(!ContextGreetings.Heard(context.data, "christmas"), "Previewing Christmas does not unlock it.");
                visibility.SelectedIndex = 0;
                check(context.ReplayBubble(ContextGreetings.GuideKey, "national-day") is null &&
                    context.birds.Single(b => b.Speaking).CurrentSpeech == ContextGreetings.CalendarPreviewLine("国庆节", zh),
                    "An available bird can replay an unlocked entry on the desktop.");
                var replay = context.birds.Single(b => b.Speaking);
                replay.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                replay.ClearSpeech();
                context.birdhouse?.Close();
                check(JsonNode.DeepEquals(storage.Load()["contextGreetingDates"], seen["contextGreetingDates"]),
                    "Replay does not touch the once-per-day greeting date.");

                local = termDay;
                ContextGreetings.WriteCategories(context.Settings, western);
                Step(31);
                check(!context.birds.Any(b => b.Speaking), "A Qingming greeting is absent when only Western holidays are enabled.");
                ContextGreetings.WriteCategories(context.Settings, terms | mainland);
                Step(31);
                Present(calendar, "qingming.png");
                check(ContextGreetings.Seen(storage.Load(), calendar, termKey) && ContextGreetings.Heard(storage.Load(), "qingming"),
                    "Qingming unlocks a single entry.");

                local = nightStart.AddMinutes(-1);
                Step(31);
                check(probes == 0, "Late-night greetings never sample activity before 23:00.");
                local = nightStart;
                context.Settings["bubbles"] = false;
                Step(2);
                check(probes == 0 && !context.birds.Any(b => b.Speaking), "The master bubble switch suppresses default late-night greetings.");
                context.Settings["bubbles"] = true;
                Step(2);
                check(probes == 1 && !context.birds.Any(b => b.Speaking), "The bird stays quiet when the user is inactive or the desktop is locked.");
                wasRecentlyActive = true;
                foreach (var bird in context.birds) bird.Motion.TaskPose("eat", 2);
                Step(20);
                check(probes == 1 && !context.birds.Any(b => b.Speaking), "Busy birds neither probe nor interrupt their activity.");
                foreach (var bird in context.birds) Place(bird, bird.Motion.Position);
                Step(2);
                check(probes == 2 && context.birds.Single(b => b.Speaking).CurrentSpeech?.Contains("我陪你") == true,
                    "A recently active desktop receives the short check-in, even if the legacy setting was off.");
                Present(night);
                local = nightStart.AddHours(2);
                Step(31);
                check(probes == 2 && !context.birds.Any(b => b.Speaking), "Passing midnight does not repeat the check-in.");
            }
            finally { context.ExitThread(); }

            void Step(double amount) { context.activeTime += amount; context.AdvanceCompany(1); }
            void Present(ContextGreetings.Kind kind, string? frame = null)
            {
                var bird = context.birds.Single(b => b.InSpeechChannel(ContextGreetings.Channel(kind)));
                var now = context.clock.Elapsed.TotalSeconds;
                var positions = new List<Rectangle>();
                bird.Render(now);
                bird.PresentSpeech(now, positions);
                if (frame is not null)
                {
                    var screenshots = Path.Combine(output, "screenshots");
                    Directory.CreateDirectory(screenshots);
                    SaveGreetingScreenshot(bird, positions.Single(), suite, Path.Combine(screenshots, frame));
                }
                bird.ClearSpeech();
            }
        }

        var reloaded = storage.Load();
        check(ContextGreetings.Seen(reloaded, night, DateOnly.FromDateTime(nightStart)) &&
            !ContextGreetings.Seen(reloaded, night, DateOnly.FromDateTime(nightStart.AddDays(1))) &&
            SaveFile.Read(reloaded["profiles"]![0], "nickname", "") == "Dot" && reloaded["collection"]!.AsArray().Count == 1 &&
            new BubbleProgress(reloaded).Heard("crow", "crow/click/1") && ContextGreetings.Heard(reloaded, "mid-autumn"),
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

        TestGreetingPreviews(output, check);
    }
}
