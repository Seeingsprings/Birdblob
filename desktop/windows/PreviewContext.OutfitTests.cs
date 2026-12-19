using System.Drawing.Imaging;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestOutfits(string output, Sprites sprites, Action<bool, string> check)
    {
        foreach (var (species, pose) in sprites.OutfitPoses)
        for (var frame = 0; frame < pose.Frames; frame++)
        {
            var right = sprites.ChristmasHatBounds(species, pose, frame, 1, pose.X, pose.Y, 1);
            var left = sprites.ChristmasHatBounds(species, pose, frame, 1, pose.X, pose.Y, -1);
            var headroom = BirdOutfits.Headroom(species);
            var canvas = new Rectangle(0, -headroom, pose.Width, pose.Height + headroom);
            check(pose.Key is BirdTricks.Roach or BirdTricks.RoachDown
                ? right.IsEmpty && left.IsEmpty
                : right.Width > 0 && canvas.Contains(right) && canvas.Contains(left) &&
                    left.Left + right.Right == 2 * pose.X && left.Top == right.Top,
                $"Outfit fits the sprite canvas and mirrors with the bird: {species}/{pose.Key}/{frame}");
        }
        foreach (var species in new[] { "crow", "heron", "sparrow" })
        {
            var art = BirdOutfits.Art(species);
            var sheet = sprites.Get(art, 0);
            var white = Color.FromArgb(0xfc, 0xf5, 0xeb).ToArgb();
            var rows = Enumerable.Range(0, art.Height);
            int LastFurRow(int x, int width) => rows.Where(y =>
                Enumerable.Range(x, width).Any(column => sheet.GetPixel(column, y).ToArgb() == white)).DefaultIfEmpty(-1).Max();
            var brim = LastFurRow(art.X, art.Width - art.X);
            var pom = LastFurRow(0, art.Width / 3);
            check(brim >= 0 && pom - brim >= 5 &&
                rows.Any(y => y >= art.Y && Enumerable.Range(0, art.Width / 3)
                    .Count(x => sheet.GetPixel(x, y).ToArgb() == white) >= 5),
                $"{species} keeps the broad white brim and round hanging pom from the approved swatch.");
        }
        DrawPoseReview(Path.Combine(output, "christmas-hat-poses.png"));
        using (var swatch = new Bitmap(312, 232))
        {
            using var graphics = Graphics.FromImage(swatch);
            graphics.Clear(Color.FromArgb(48, 53, 64));
            var clip = BirdOutfits.Art("crow");
            sprites.Draw(graphics, clip, 0, 8, 32 + clip.X * 8, 32 + clip.Y * 8, 1, 0);
            swatch.Save(Path.Combine(output, "christmas-hat-swatch.png"), ImageFormat.Png);
        }

        var suite = Path.Combine(output, "outfit-check");
        var store = new SaveFile(Path.Combine(suite, "profile"));
        store.Write(SaveFile.Parse("""
            {"version":2,"settings":{"birds":["dove","dove","heron"],"language":"zh-CN","muted":true},
             "profiles":[{"id":"pearl","nickname":"小珍珠"},{"id":"rice","nickname":"米团"},
                         {"id":"heron","nickname":"小夜","outfit":false,"perch":{"x":0.5,"y":0.8}}],
             "collection":[{"kind":"ring","count":3,"discoveredAt":"2026-01-01T00:00:00.000Z"}],
             "bubbleGuide":{"dove":{"heard":[],"affection":true,"celebrated":true}}}
            """));
        check(SaveFile.Defaults()["profiles"]!.AsArray().All(p => p![BirdOutfits.Field] is null) &&
            store.Load()["profiles"]!.AsArray().All(p => p![BirdOutfits.Field] is null),
            "New, legacy and invalid outfit preferences are undressed.");

        using (var context = new PreviewContext(store, suite, []))
        {
            try
            {
                var (picker, none, hat, _, _) = OpenOutfits(context);
                var first = context.birds[0];
                var second = context.birds[1];
                check(picker.Items.Count == 6 && picker.SelectedIndex == 0 && none.Selected &&
                    picker.Items.Cast<OutfitPanel.Entry>().Count(entry => entry.ResidentId is null) == 3,
                    "Outfits starts on the selected undressed resident and adds the three uninvited species.");
                picker.SelectedIndex = 1;
                check(context.houseView!.Selected?.Id == "rice" && none.Selected,
                    "The picker selects an individual even when two birds have the same species.");
                var bodyPoint = new Point((int)second.Motion.Position.X, (int)second.Motion.Position.Y - 24 * second.Motion.Scale);
                var hadBody = second.OnBody(bodyPoint);
                hat.PerformClick();
                check(hat.Selected && !none.Selected && !BirdOutfits.WearsHat(first.Motion.Profile) &&
                    BirdOutfits.WearsHat(second.Motion.Profile) && HasRenderedHat(second) && !HasRenderedHat(first),
                    "Choosing the hat updates the live desktop sprite and this resident alone.");
                check(hadBody && second.OnBody(bodyPoint), "The unmodified body stays a valid pet/drag target.");
                var saved = store.Load();
                check(SaveFile.Read(saved["profiles"]![1], "nickname", "") == "米团" &&
                    SaveFile.Read(saved["collection"]![0], "count", 0) == 3 &&
                    SaveFile.Read(saved["bubbleGuide"]!["dove"], "affection", false),
                    "Dressing preserves nicknames, collected items and affection.");
                picker.SelectedIndex = 0;
                check(none.Selected, "Switching to another resident also switches the shown outfit.");
                picker.SelectedIndex = 1;
                var form = context.birdhouse!;
                using var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height);
                context.houseView.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(output, "christmas-hat-birdhouse.png"), ImageFormat.Png);

                form.ClientSize = new Size(PixelUi.Px(form, 390), PixelUi.Px(form, 350));
                var panel = context.outfitPanel!;
                var portrait = panel.Controls.OfType<Panel>().Single();
                check(portrait.Height >= PixelUi.Px(panel, 74) && panel.ClientRectangle.Contains(portrait.Bounds) &&
                    panel.ClientRectangle.Contains(hat.Bounds), $"The outfit preview and controls fit a narrow Birdhouse " +
                    $"(DPI {panel.DeviceDpi}, viewport {panel.ClientRectangle}, portrait {portrait.Bounds}, hat {hat.Bounds}).");

                picker.SelectedIndex = 2;
                hat.PerformClick();
                var nightHeron = context.birds[2];
                var now = context.clock.Elapsed.TotalSeconds;
                check(HasRenderedHat(nightHeron), "The night heron wears the hat before its dash.");
                nightHeron.Motion.TaskPose("neck_super_hold", 1);
                nightHeron.Render(now);
                var peakFrame = Path.Combine(suite, "heron-peak.png");
                nightHeron.SaveFrame(peakFrame);
                using (var peak = new Bitmap(peakFrame))
                    check(Enumerable.Range(0, peak.Width).Any(x => peak.GetPixel(x, 0).A == 255),
                        "The full-height night heron's hat renders into the added top rows.");
                nightHeron.Motion.Start(BirdTricks.Roach, user: true);
                now += .1;
                nightHeron.Render(now);
                check(nightHeron.Motion.State == BirdTricks.Roach && !HasRenderedHat(nightHeron),
                    "The real dash sprite temporarily hides the hat.");
                for (var tick = 0; tick < 600 && nightHeron.Motion.State == BirdTricks.Roach; tick++)
                    nightHeron.Motion.Tick(1d / 30, autonomous: false);
                nightHeron.Render(now + 5);
                check(BirdOutfits.WearsHat(nightHeron.Motion.Profile) && HasRenderedHat(nightHeron),
                    "The hat returns as soon as the night heron finishes the dash.");
            }
            finally { context.ExitThread(); }
        }
        using (var reopened = new PreviewContext(store, suite, []))
        {
            try
            {
                var (picker, none, hat, _, _) = OpenOutfits(reopened);
                picker.SelectedIndex = 1;
                check(hat.Selected && HasRenderedHat(reopened.birds[1]), "The hat survives a new application session.");
                none.PerformClick();
                check(none.Selected && !HasRenderedHat(reopened.birds[1]) &&
                    store.Load()["profiles"]![1]![BirdOutfits.Field] is null, "Taking the hat off clears the rendered pixels and the stored choice.");
            }
            finally { reopened.ExitThread(); }
        }

        bool HasRenderedHat(BirdSpriteWindow bird) => FrameHasHat(bird, suite);

        void DrawPoseReview(string path)
        {
            const int tileWidth = 158, rowHeight = 166;
            using var image = new Bitmap(tileWidth * 4, rowHeight * 7);
            using var graphics = Graphics.FromImage(image);
            graphics.Clear(PixelPaper.Cream);
            using var font = new Font("Microsoft YaHei UI", 11, FontStyle.Regular, GraphicsUnit.Pixel);
            using var dark = new SolidBrush(Color.FromArgb(48, 53, 64));
            string[] names = ["乌鸦", "夜鹭", "海鸥", "斑鸠", "麻雀"];
            for (var i = 0; i < SaveFile.Species.Length; i++)
            {
                var species = SaveFile.Species[i];
                Paint(i, 0, species, "idle", 0, 1, names[i] + " · 站立");
                Paint(i, 1, species, "walk", 1, -1, "朝左走");
                Paint(i, 2, species, "eat", 3, 1, "低头吃");
                Paint(i, 3, species, "fly", 1, -1, "朝左飞");
            }
            Paint(5, 0, "heron", "neck_extend", 4, 1, "伸脖子");
            Paint(5, 1, "heron", "neck_hold", 0, -1, "伸脖子 · 保持");
            Paint(5, 2, "heron", "neck_super_hold", 0, 1, "伸长脖子");
            Paint(5, 3, "heron", "neck_super_retract", 4, -1, "收回脖子");
            Paint(6, 0, "heron", BirdTricks.Roach, 0, 1, "冲角 · 向右上");
            Paint(6, 1, "heron", BirdTricks.Roach, 0, -1, "冲角 · 向左上");
            Paint(6, 2, "heron", BirdTricks.RoachDown, 0, 1, "冲角 · 向右下");
            Paint(6, 3, "heron", BirdTricks.RoachDown, 0, -1, "冲角 · 向左下");
            image.Save(path, ImageFormat.Png);

            void Paint(int row, int column, string species, string state, int frame, int facing, string label)
            {
                var bounds = new Rectangle(column * tileWidth + 2, row * rowHeight + 2, tileWidth - 4, rowHeight - 4);
                var darkTile = column % 2 == 1;
                if (darkTile) graphics.FillRectangle(dark, bounds);
                else PixelPaper.Card(graphics, bounds, PixelPaper.Sheet, PixelPaper.Line, 1);
                var clip = sprites.Definition(species, state);
                frame = Math.Min(frame, clip.Frames - 1);
                var scale = row >= 5 ? 1 : 2;
                var sheet = sprites.Get(clip, 0);
                int left = clip.Width, top = clip.Height, right = 0, bottom = 0;
                for (var py = 0; py < clip.Height; py++)
                for (var px = 0; px < clip.Width; px++)
                {
                    if (sheet.GetPixel(frame * clip.Width + px, py).A == 0) continue;
                    left = Math.Min(left, px);
                    top = Math.Min(top, py);
                    right = Math.Max(right, px + 1);
                    bottom = Math.Max(bottom, py + 1);
                }
                var content = Rectangle.FromLTRB(
                    (facing == 1 ? left - clip.X : clip.X - right) * scale, (top - clip.Y) * scale,
                    (facing == 1 ? right - clip.X : clip.X - left) * scale, (bottom - clip.Y) * scale);
                var hat = sprites.ChristmasHatBounds(species, clip, frame, scale, 0, 0, facing);
                if (!hat.IsEmpty) content = Rectangle.Union(content, hat);
                var x = bounds.Left + (bounds.Width - content.Width) / 2 - content.Left;
                var y = bounds.Top + (bounds.Height - 22 - content.Height) / 2 - content.Top;
                sprites.Draw(graphics, clip, frame, scale, x, y, facing, 0);
                sprites.DrawChristmasHat(graphics, species, clip, frame, scale, x, y, facing, 0);
                TextRenderer.DrawText(graphics, label, font, new Rectangle(bounds.X, bounds.Bottom - 19, bounds.Width, 17),
                    darkTile ? Color.White : PixelPaper.Ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    private static (ComboBox Picker, PaperButton None, PaperButton Hat, PaperButton AllOn, PaperButton AllOff)
        OpenOutfits(PreviewContext context)
    {
        context.timer.Stop();
        context.ShowBirdhouse();
        context.birdhouse!.Opacity = 0;
        context.houseView!.Controls.OfType<Button>().Single(button => button.Text == "装束").PerformClick();
        var panel = context.outfitPanel!;
        PaperButton Action(string text) => panel.Controls.OfType<PaperButton>().Single(button => button.Text == text);
        return (panel.Controls.OfType<ComboBox>().Single(), Action("不戴"), Action("圣诞帽"),
            Action("全部戴帽"), Action("全部摘帽"));
    }

    internal static void TestOutfitInvitations(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "outfit-invitations");
        var store = new SaveFile(Path.Combine(suite, "profile"));
        store.Write(SaveFile.Parse("""
            {"version":2,"settings":{"birds":[],"language":"zh-CN","muted":true},"collection":[]}
            """));
        var invalid = SaveFile.Parse("""
            {"version":2,"settings":{"birds":[]},"inviteOutfits":{"owl":"christmas-hat","dove":true,
            "crow":"christmas-hat","heron":"other"},"collection":[]}
            """);
        check(SaveFile.Species.Where(kind => BirdOutfits.HatForInvite(invalid, kind)).SequenceEqual(["crow"]) &&
            invalid["inviteOutfits"]!.AsObject().Count == 1, "Only supported species and outfits are loaded as invitation presets.");

        using (var context = new PreviewContext(store, suite, []))
        {
            try
            {
                var (picker, none, hat, _, _) = OpenOutfits(context);
                check(picker.Items.Cast<OutfitPanel.Entry>().Select(entry => entry.Species).SequenceEqual(SaveFile.Species) &&
                    picker.Items.Cast<OutfitPanel.Entry>().All(entry => entry.ResidentId is null && entry.Label.EndsWith(" · 尚未邀请")),
                    "An empty birdhouse presents all five uninvited species.");
                Pick(picker, "sparrow");
                check(none.Selected, "A species with no invitation preset starts without a hat.");
                hat.PerformClick();
                var saved = store.Load();
                check(hat.Selected && picker.SelectedItem is OutfitPanel.Entry { Species: "sparrow", ResidentId: null } &&
                    BirdOutfits.HatForInvite(saved, "sparrow") && !BirdOutfits.HatForInvite(saved, "heron") &&
                    context.birds.Count == 0 && saved["profiles"]!.AsArray().Count == 0,
                    "An uninvited bird can dress without affecting any other species or creating a resident.");
            }
            finally { context.ExitThread(); }
        }

        using (var context = new PreviewContext(store, suite, []))
        {
            try
            {
                var (picker, none, hat, allOn, allOff) = OpenOutfits(context);
                Pick(picker, "sparrow");
                var form = context.birdhouse!;
                form.ClientSize = new(PixelUi.Px(form, 390), PixelUi.Px(form, 350));
                var panel = context.outfitPanel!;
                using (var image = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                {
                    context.houseView!.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                    check(hat.Selected && ImageHasHat(image), "A restarted uninvited bird preview draws the saved hat.");
                    image.Save(Path.Combine(output, "christmas-hat-invite.png"), ImageFormat.Png);
                }
                check(allOn.Visible && allOff.Visible && panel.ClientRectangle.Contains(allOn.Bounds) &&
                    panel.ClientRectangle.Contains(allOff.Bounds) && !allOn.Bounds.IntersectsWith(allOff.Bounds),
                    "The bulk controls fit the narrow Chinese Birdhouse.");
                int DoubleDpi(int n) => (int)Math.Round(n * 192d / panel.DeviceDpi);
                var fullDpi = OutfitPanel.MeasureLayout(new(690, 282), 192, DoubleDpi(picker.PreferredHeight),
                    new(DoubleDpi(none.DesignWidth()), DoubleDpi(hat.DesignWidth())),
                    new(DoubleDpi(allOn.DesignWidth()), DoubleDpi(allOff.DesignWidth())));
                check(new Rectangle(0, 0, 690, 282).Contains(fullDpi.AllOn) &&
                    new Rectangle(0, 0, 690, 282).Contains(fullDpi.AllOff) &&
                    !fullDpi.Portrait.IntersectsWith(fullDpi.AllOff),
                    "At 200% layout metrics the narrow panel still fits both actions beside the preview.");

                context.InviteToHouse("sparrow");
                context.InviteToHouse("dove");
                context.timer.Stop();
                var sparrow = context.birds[0];
                var dove = context.birds[1];
                check(context.birds.Count == 2 && FrameHasHat(sparrow, suite) && !FrameHasHat(dove, suite),
                    "A new resident inherits its species preset, and a species without one starts undressed.");
                (picker, _, _, allOn, allOff) = OpenOutfits(context);
                Pick(picker, "heron");
                allOn.PerformClick();
                check(context.birds.All(bird => FrameHasHat(bird, suite)) &&
                    picker.SelectedItem is OutfitPanel.Entry { Species: "heron", ChristmasHat: true } &&
                    SaveFile.Species.All(kind => BirdOutfits.HatForInvite(store.Load(), kind)),
                    "Bulk dress updates all live birds, the selected uninvited preview and all five invitation defaults.");
            }
            finally { context.ExitThread(); }
        }

        using (var context = new PreviewContext(store, suite, []))
        {
            try
            {
                var (picker, none, hat, _, allOff) = OpenOutfits(context);
                Pick(picker, "sparrow", invited: true);
                check(hat.Selected && context.birds.All(bird => FrameHasHat(bird, suite)) &&
                    SaveFile.Species.All(kind => BirdOutfits.HatForInvite(context.data, kind)), "Bulk hats survive a restart.");
                none.PerformClick();
                check(none.Selected && !FrameHasHat(context.birds[0], suite) && FrameHasHat(context.birds[1], suite) &&
                    BirdOutfits.HatForInvite(context.data, "sparrow"), "Editing one resident overrides bulk dress only for that resident.");
                Pick(picker, "heron");
                using (new FileStream(store.Pathname, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var failed = false;
                    try { context.ChangeOutfits(context.birds, SaveFile.Species, wear: false); }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException) { failed = true; }
                    check(failed && FrameHasHat(context.birds[1], suite) &&
                        SaveFile.Species.All(kind => BirdOutfits.HatForInvite(context.data, kind)) && hat.Selected,
                        "A failed bulk save leaves both resident outfits and invitation presets unchanged.");
                }
                allOff.PerformClick();
                check(none.Selected && context.birds.All(bird => !FrameHasHat(bird, suite)) &&
                    SaveFile.Species.All(kind => !BirdOutfits.HatForInvite(store.Load(), kind)),
                    "Bulk removal updates the active flock, the uninvited selection, and future invitations.");
            }
            finally { context.ExitThread(); }
        }

        using (var context = new PreviewContext(store, suite, []))
        {
            try
            {
                context.timer.Stop();
                context.Add("heron");
                check(context.birds.Count == 3 && context.birds.All(bird => !FrameHasHat(bird, suite)),
                    "After another restart, previously dressed residents and a later invitation stay undressed.");
            }
            finally { context.ExitThread(); }
        }

        static void Pick(ComboBox picker, string species, bool invited = false) =>
            picker.SelectedItem = picker.Items.Cast<OutfitPanel.Entry>()
                .Single(entry => entry.Species == species && (entry.ResidentId is not null) == invited);
    }

    internal static void TestChristmasOutfits(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "christmas-outfit");
        var store = new SaveFile(Path.Combine(suite, "profile"));
        store.Write(SaveFile.Parse("""
            {"version":2,"settings":{"birds":["crow","heron","gull","dove","sparrow"],"language":"zh-CN","muted":true},
             "profiles":[{"id":"crow"},{"id":"heron"},{"id":"gull"},{"id":"dove","outfit":"christmas-hat"},{"id":"sparrow"}],
             "collection":[]}
            """));

        using var context = new PreviewContext(store, suite, []);
        try
        {
            context.timer.Stop();
            context.returnPending = false;
            var christmas = new DateTime(2026, 12, 25, 14, 0, 0);
            context.localClock = () => christmas;
            foreach (var bird in context.birds)
            {
                var area = bird.Motion.Area;
                Place(bird, new(area.Left + area.Width * .5f, area.Top + area.Height * .74f));
            }
            context.RenderFlock(context.clock.Elapsed.TotalSeconds);
            check(context.birds.Select(bird => bird.Motion.Species).SequenceEqual(SaveFile.Species) &&
                context.birds.Where(bird => FrameHasHat(bird, suite)).Select(bird => bird.Motion.Species).SequenceEqual(["dove"]),
                "Before the greeting, all five species are present and only the dressed resident wears the hat.");
            check(!context.TryContextGreeting(christmas), "Christmas hats follow the calendar opt-in.");
            ContextGreetings.WriteCategories(context.Settings, CalendarGreetingCategories.WesternHolidays);
            check(!context.TryContextGreeting(christmas.AddDays(-1)) && !context.TryContextGreeting(christmas.AddDays(1)),
                "Christmas hats are not scheduled on the 24th or 26th.");
            context.Settings["bubbles"] = false;
            check(!context.TryContextGreeting(christmas), "Turning off bubbles also suppresses the Christmas event.");
            context.Settings["bubbles"] = true;

            context.activeTime = context.welcomeQuietUntil + 1;
            context.AdvanceCompany(1);
            var now = context.clock.Elapsed.TotalSeconds;
            context.RenderFlock(now);
            check(context.birds.Count(bird => bird.ChristmasGreetingAt(now)) == 1,
                "The ordinary companion scheduler starts a single Christmas greeting after the startup quiet period.");
            var speaker = context.birds.Single(bird => bird.ChristmasGreetingAt(now));
            var positions = new List<Rectangle>();
            speaker.PresentSpeech(now, positions);
            check(positions.Count == 1 && speaker.CurrentSpeech?.StartsWith("🎄 圣诞节快乐！") == true &&
                context.birds.All(bird => FrameHasHat(bird, suite)),
                "The scheduled Christmas bubble appears with the approved hat drawn on all five species.");
            var saved = store.Load();
            check(ContextGreetings.Heard(saved, ContextGreetings.ChristmasId) &&
                saved["profiles"]!.AsArray().OfType<JsonObject>().Where(BirdOutfits.WearsHat)
                    .Select(profile => SaveFile.Read(profile, "id", "")).SequenceEqual(["dove"]),
                "The actual holiday greeting is recorded, while only the manually chosen outfit is saved.");
            SaveGreetingScreenshot(speaker, positions.Single(), suite, Path.Combine(output, "christmas-outfit-greeting.png"));
            speaker.PresentSpeech(now + 30, []);
            context.RenderFlock(now + 30, fullFrame: false);
            check(context.birds.Where(bird => FrameHasHat(bird, suite)).Select(bird => bird.Motion.Species).SequenceEqual(["dove"]),
                "When the greeting expires, the flock goes back to its individual outfit choices.");
            speaker.ClearSpeech();
            check(!context.TryContextGreeting(christmas), "The automatic Christmas greeting does not run twice in one day.");
        }
        finally { context.ExitThread(); }
    }

    private static bool FrameHasHat(BirdSpriteWindow bird, string directory)
    {
        var path = Path.Combine(directory, "sprite.png");
        bird.SaveFrame(path);
        using var image = new Bitmap(path);
        return ImageHasHat(image);
    }

    private static bool ImageHasHat(Bitmap image)
    {
        var red = Color.FromArgb(0xDA, 0x59, 0x66).ToArgb();
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
            if (image.GetPixel(x, y).ToArgb() == red) return true;
        return false;
    }
}
