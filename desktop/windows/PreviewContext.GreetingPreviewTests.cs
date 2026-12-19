using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private static void TestGreetingPreviews(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "greeting-preview");
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var save = SaveFile.Defaults();
        ContextGreetings.WriteCategories(save["settings"]!.AsObject(), CalendarGreetingCategories.None);
        save["contextGreetingDates"] = new JsonObject { ["calendar"] = "2026-10-31", ["late-night"] = "2026-11-01" };
        save["calendarBubbleGuide"] = new JsonObject { ["halloween"] = true };
        save["profiles"]![1]!["nightmare"] = "2026-11-01";
        storage.Write(save);
        using var context = new PreviewContext(storage, suite, []);
        try
        {
            context.timer.Stop();
            var menu = context.TrayMenu().SingleOrDefault(choice => choice.Text == "预览问候");
            check((menu is not null) == Program.LocalPreview, "The preview submenu exists only in a local test build.");
            if (menu?.Children is not { } choices) return;
            context.localClock = () => new DateTime(2026, 12, 4, 14, 0, 0);
            var now = context.clock.Elapsed.TotalSeconds;
            var crow = context.birds[0];
            var heron = context.birds[1];
            foreach (var bird in context.birds)
            {
                var area = bird.Motion.Area;
                Place(bird, new(area.Left + area.Width * .5f, area.Top + area.Height * .74f));
                bird.Render(now);
            }
            check(menu.Enabled && choices.Select(choice => choice.Text).SequenceEqual(["圣诞节", "春节", "深夜「你醒啦？」"]),
                "All three greetings are available on an ordinary afternoon with the calendar off.");
            var screenshots = Path.Combine(output, "screenshots");
            Directory.CreateDirectory(screenshots);
            Show(choices[0], crow, "🎄 圣诞节快乐！树顶", "christmas");
            check(context.birds.All(b => b.GreetingHat), "Christmas preview also dresses the flock outside December 25.");
            Show(choices[1], crow, "🧧 春节快乐！我的红包", "spring-festival");
            check(context.birds.All(b => !b.GreetingHat), "Replacing the preview ends the temporary Christmas outfit.");
            crow.ClearSpeech();
            check(context.ReplayBubble(ContextGreetings.GuideKey, "halloween", preview: true) is null,
                "Halloween can be previewed from the guide with holiday greetings turned off.");
            var halloween = new List<Rectangle>();
            crow.PresentSpeech(now, halloween);
            SaveGreetingScreenshot(crow, halloween.Single(), suite, Path.Combine(screenshots, "halloween.png"));
            Show(choices[2], crow, "可我们是乌鸦呀", null);
            context.OpenBirdhouse(birdId: heron.Motion.Id);
            Show(choices[2], heron, "可我们是夜鹭呀", "nightmare");
            context.birdhouse?.Close();
            context.CancelStories();
            check(context.birds.All(b => !b.Speaking) &&
                new[] { "contextGreetingDates", "calendarBubbleGuide" }.All(key =>
                    JsonNode.DeepEquals(context.data[key], save[key]) && JsonNode.DeepEquals(storage.Load()[key], save[key])) &&
                JsonNode.DeepEquals(heron.Motion.Profile["nightmare"], save["profiles"]![1]!["nightmare"]),
                "Preview is interruptible and never changes production history or guide progress.");
            context.Settings["bubbles"] = false;
            check(!context.TrayMenu().Single(choice => choice.Text == "预览问候").Enabled,
                "The preview menu respects the master bubble switch.");
            context.Settings["bubbles"] = true;
            context.HideBirds();
            check(!context.TrayMenu().Single(choice => choice.Text == "预览问候").Enabled,
                "The preview requires a bird on the desktop.");

            void Show(MenuChoice choice, BirdSpriteWindow bird, string fragment, string? file)
            {
                for (var replay = 0; replay < 2; replay++)
                {
                    choice.Run!();
                    var positions = new List<Rectangle>();
                    context.RenderFlock(now);
                    bird.PresentSpeech(now, positions);
                    check(bird.InSpeechChannel(GreetingPreviewChannel) && bird.CurrentSpeech?.Contains(fragment) == true &&
                        positions.Count == 1, $"The actual {choice.Text} bubble can be replayed for the chosen bird.");
                    if (replay == 1 && file is not null)
                        SaveGreetingScreenshot(bird, positions[0], suite, Path.Combine(screenshots, file + ".png"));
                }
            }
        }
        finally { context.ExitThread(); }
    }

    private static void SaveGreetingScreenshot(BirdSpriteWindow bird, Rectangle speech, string output, string filename)
    {
        // Use the pixels from both actual layered windows, on a neutral desktop crop.
        var spritePath = Path.Combine(output, "bird-layer.png");
        var speechPath = Path.Combine(output, "speech-layer.png");
        bird.SaveFrame(spritePath);
        bird.SaveSpeechFrame(speechPath);
        using var sprite = new Bitmap(spritePath);
        using var bubble = new Bitmap(speechPath);
        var ink = InkBounds(sprite, new Rectangle(0, 0, sprite.Width, sprite.Height));
        var spriteOrigin = bird.FrameOrigin;
        ink.Offset(spriteOrigin);
        var crop = Rectangle.Union(ink, speech);
        crop.Inflate(22, 20);
        using var image = new Bitmap(crop.Width, crop.Height);
        using var g = Graphics.FromImage(image);
        g.Clear(Color.FromArgb(210, 224, 232));
        g.DrawImageUnscaled(sprite, spriteOrigin.X - crop.Left, spriteOrigin.Y - crop.Top);
        g.DrawImageUnscaled(bubble, speech.Left - crop.Left, speech.Top - crop.Top);
        image.Save(filename, System.Drawing.Imaging.ImageFormat.Png);
    }

    private static Rectangle InkBounds(Bitmap image, Rectangle sample)
    {
        var left = sample.Right; var top = sample.Bottom; var right = sample.Left; var bottom = sample.Top;
        for (var y = sample.Top; y < sample.Bottom; y++)
            for (var x = sample.Left; x < sample.Right; x++)
            {
                if (image.GetPixel(x, y).A == 0) continue;
                left = Math.Min(left, x); top = Math.Min(top, y);
                right = Math.Max(right, x + 1); bottom = Math.Max(bottom, y + 1);
            }
        return right > left && bottom > top ? Rectangle.FromLTRB(left, top, right, bottom) : Rectangle.Empty;
    }
}
