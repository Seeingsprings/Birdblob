using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class FullTests
{
    internal static void Run(string output, Action<bool, string> check)
    {
        using (var font = new Font("Microsoft YaHei UI", 13, GraphicsUnit.Pixel))
        {
            const string zh = "嘘……我好像发现了一件亮晶晶。等等，那是我的倒影吗？";
            const string en = "Shh… I think I found a shiny. Wait, is that my reflection?";
            var area = new Size(1280, 720);
            var shortLine = SpeechBubble.FitLine("Hi!", font, area, 15, 9, 1);
            var zhLine = SpeechBubble.FitLine(zh, font, area, 15, 9, 1);
            var enLine = SpeechBubble.FitLine(en, font, area, 15, 9, 1);
            check(zhLine.Text == zh && enLine.Text == en && zhLine.Size.Width > 232 && enLine.Size.Width > 232 &&
                shortLine.Size.Width < zhLine.Size.Width && zhLine.Size.Height == shortLine.Size.Height &&
                enLine.Size.Height == shortLine.Size.Height, "Long Chinese and English speech uses the same one-row height.");
            check(SpeechBubble.FitLine("One\r\nTwo\u2028Three", font, area, 15, 9, 1).Text == "One Two Three",
                "Hard line breaks in speech are flattened.");
            var narrow = new Size(145, 500);
            var clipped = SpeechBubble.FitLine(zh, font, narrow, 15, 9, 1);
            check(clipped.Text.Length < zh.Length && clipped.Text.EndsWith('…') && clipped.Size.Width < narrow.Width &&
                clipped.Size.Height == shortLine.Size.Height, "A screen narrower than the message gets a single line with an ellipsis.");
        }
        foreach (var scale in new[] { 1, 2 })
        {
            var area = new Rectangle(0, 0, 1280 * scale, 720 * scale);
            using var font = new Font("Microsoft YaHei UI", 13 * scale, GraphicsUnit.Pixel);
            var single = SpeechBubble.FitLine("Hi!", font, area.Size, 15 * scale, 9 * scale, scale);
            foreach (var language in new[] { "zh-CN", "zh-TW", "en" })
            foreach (var (species, id) in new[] { ("heron", "heron/evening/3"), ("crow", "crow/idle/5"), ("heron", "heron/idle/13") })
            {
                var text = ItemCatalog.Shared.ReplayLine(language, species, id)!.Text;
                var line = SpeechBubble.FitLine(text, font, area.Size, 15 * scale, 9 * scale, scale);
                check(line.Text == text && line.Size.Height == single.Size.Height && line.Size.Width > single.Size.Width,
                    $"A long {language} companionship line fits in one row at {scale * 100}%.");
                if (species != "heron" || language == "zh-TW") continue;
                using var bubble = new SpeechBubble(text, scale, large: false, top: false);
                bubble.Present(new Point(540, 220), area, []);
                var sample = id == "heron/idle/13" ? "reflection" : "company";
                bubble.SaveFrame(Path.Combine(output, $"{sample}-{language}-{scale * 100}.png"));
            }
        }
        foreach (var scale in new[] { 1, 1.5, 2 })
        {
            var area = new Rectangle(-1100, -70, 1000, 750);
            foreach (var head in new[] { new Point(area.Left + 6, area.Top + 8), new Point(area.Right - 3, area.Bottom - 6) })
            {
                var size = new Size((int)(180 * scale), (int)(58 * scale));
                var used = new List<Rectangle>();
                for (var i = 0; i < 6; i++)
                {
                    var next = SpeechBubble.Place(head, area, size, used);
                    check(area.Contains(next) && !used.Any(r => r.IntersectsWith(next)), "Grouped speech avoids overlap at display edges and mixed scaling.");
                    used.Add(next);
                }
            }
        }
        static BirdFall Drop(double strength, double bounce, int fps, int tenths)
        {
            var fall = new BirdFall(350);
            for (var i = 0; i < fps * tenths / 10; i++) fall.Advance(1d / fps, strength, bounce);
            return fall;
        }
        for (var i = 0; i <= 25; ++i)
        {
            var first = Drop(.5, 1, 30, i);
            foreach (var fps in new[] { 60, 120 })
            {
                var other = Drop(.5, 1, fps, i);
                check(Math.Abs(first.Height - other.Height) < 1e-8 && first.Impacts == other.Impacts, "Fixed-step fall stays equivalent across cadences.");
            }
        }
        check(Drop(1, 0, 60, 3).Height < Drop(0, 0, 60, 3).Height, "Higher strength falls faster.");
        check(Drop(.5, 1, 60, 9).Height > 0 && Drop(.5, 0, 60, 9).Settled, "Bounce changes actual rebound.");
        var final = Drop(.5, 1, 120, 30);
        check(final.Settled && final.Height == 0 && final.Impacts is >= 2 and <= 3, "A strong rebound settles in no more than three landings.");

        var display = new DisplayTarget("fixture", new(-1400, -240, 1400, 1000), 1.25f);
        BirdMotion Motion(string species) => new(new JsonObject { ["id"] = species, ["species"] = species },
            display, 2, new(.5f, 1), new(42));
        const double step = 1d / 120;
        var crow = Motion("crow");
        crow.ChangeRoaming("desktop");
        crow.Drag(new(-715, 210)); crow.Release();
        for (var i = 0; i < 240; i++) crow.Tick(step, false);
        check(crow.Position.Y < display.Area.Bottom - 300 && crow.Reachable(crow.Position), "A free drag uses a perch at the release height.");
        crow.Recall();
        for (var i = 0; i < 240; i++) crow.Tick(step, false);
        check(crow.Position == crow.Home && crow.Profile["perch"]?["y"]?.GetValue<float>() == 1 && crow.Roaming == "desktop",
            "Recall settles at the bottom without switching roaming.");
        crow.ChangeRoaming("nearby");
        var anchor = crow.Home;
        for (var i = 0; i < 50; i++)
        {
            crow.Start("walk", user: true);
            for (var j = 0; j < 80; j++) crow.Tick(1d / 30, false);
            check(BirdMotion.Distance(crow.Position, anchor) <= 221 * display.Dpi, "Manual walks respect the nearby radius.");
        }
        crow.ChangeRoaming("bottom");
        crow.Drag(new(-760, 215)); crow.Release(); crow.Start("walk", user: true);
        check(crow.State == "land", "A ground command queues while falling.");
        var walked = false;
        for (var i = 0; i < 480; i++) { crow.Tick(step, false); walked |= crow.State == "walk"; }
        check(walked && crow.Position.Y == crow.Home.Y, "The queued command starts on the ground.");
        crow.Start("sleep");
        crow.Start("pet_happy", user: true);
        check(crow.State == "pet_happy", "Petting wakes a sleeping bird directly.");

        var dove = Motion("dove"); BirdMotion[] flock = [crow, dove];
        foreach (var bird in flock) bird.NeedsEnabled = true;
        var quietTime = new DateTime(2026, 11, 30, 14, 0, 0);
        var log = new List<(string Bird, string Event)>();
        var company = new Companionship();
        var save = SaveFile.Defaults();
        var now = 0d;
        void Advance(double seconds, bool needs = true, bool bubbles = true, bool available = true) =>
            company.Advance(seconds, now += seconds, flock, needs, bubbles, _ => available,
                (bird, key, _) => { log.Add((bird.Id, key)); return true; }, () => quietTime, save, (_, _) => true, () => { });
        Advance(59);
        check(log.Count == 0, "No intentions before warmup.");
        Advance(1);
        check(log.SequenceEqual(new[] { ("crow", "needs_exploration") }), "Highest personality-relative interest is requested after 60 seconds.");
        company.Begin(dove, 1, true);
        company.Cancel(dove.Id); company.Complete(dove, 1);
        Advance(1);
        check(log.Count == 1 && dove.Intentions[1] == .45, "Interrupted petting does not satisfy or speak.");
        company.Begin(dove, 1, true); company.Complete(dove, 1);
        Advance(1);
        check(log.Last() == ("dove", "thanks_closeness") && dove.Intentions[1] == 0, "Completed petting responds once.");
        Advance(298);
        check(log.Last().Bird == dove.Id && log.Last().Event.StartsWith("needs_"), "Shared intention cooldown rotates to a different bird.");
        BirdNeeds.Write(dove.Profile, dove.Intentions);
        check(BirdNeeds.Read(dove.Profile, "dove")[1] == 0, "Intentions have no offline progression on load.");

        company = new(); now = 0; log.Clear();
        save["settings"]!["careReminders"] = false;
        Advance(1799, needs: false); check(log.Count == 0, "Care waits 30 active minutes even if needs and the legacy toggle are off.");
        Advance(1, needs: false, available: false);
        Advance(20, needs: false);
        Advance(1799, needs: false);
        check(log.SequenceEqual(new[] { ("crow", "care_water") }), "Deferred reminder still has a full spacing.");
        Advance(1, needs: false);
        check(log.Last().Event == "care_stretch", "Reminders rotate themes independently of intentions.");
        company.Hide(); Advance(900, needs: false, bubbles: false); Advance(1799, needs: false);
        check(log.Count == 2, "Turning off bubbles clears active reminder time.");
        Advance(1, needs: false);
        check(log.Last().Event == "care_eyes" && save["nextCareTopic"]?.GetValue<int>() == 0, "Reminder themes persist, with no catchup after re-enabling.");
        check(Companionship.Window(new(2026, 12, 1, 0, 0, 0)) is null &&
              Companionship.Window(new(2026, 12, 1, 7, 0, 0)) == ("morning", "2026-12-01") &&
              Companionship.Window(new(2026, 12, 1, 12, 0, 0)) == ("midday", "2026-12-01") &&
              Companionship.Window(new(2026, 12, 1, 14, 0, 0)) is null &&
              Companionship.Window(new(2026, 12, 1, 19, 0, 0)) == ("evening", "2026-12-01"), "Greetings respect the three local time windows.");
        company = new(); now = 0; log.Clear(); quietTime = new(2026, 12, 1, 8, 0, 0);
        Advance(1, needs: false); Advance(35, needs: false);
        quietTime = quietTime.AddDays(-1); Advance(10, needs: false);
        check(log.SequenceEqual(new[] { ("crow", "morning") }), "One flock greeting per local period, even after a clock rollback.");
        quietTime = new(2026, 12, 1, 12, 0, 0); Advance(2, needs: false);
        quietTime = quietTime.AddHours(7); Advance(5, needs: false);
        check(log.Last().Event == "midday", "A second scheduled greeting waits for the shared cooldown.");
        Advance(25, needs: false);
        check(log.Last().Event == "evening", "The deferred greeting can play within its own period.");
        company = new(); now = 0; log.Clear(); quietTime = quietTime.Date.AddHours(14);
        BirdMotion[] three = [crow, dove, Motion("gull")];
        for (var i = 0; i < 9; i++)
            company.Advance(1800, now += 1800, three, false, true, _ => true,
                (bird, key, _) => { log.Add((bird.Id, key)); return true; }, () => quietTime, save, (_, _) => true, () => { });
        check(log.Distinct().Count() == 9, "Three residents can all hear all three reminder themes; rotations do not lock together.");
    }
}
