using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Birdblob.Windows;

internal static class SparrowReview
{
    internal static void Render(string directory)
    {
        Directory.CreateDirectory(directory);
        const int width = 680, height = 368, fps = 24, baseline = 294;
        var display = new DisplayTarget("review", new(0, 0, width, 480), 1);
        BirdMotion Create(float x, int seed) => new(new() { ["species"] = "sparrow", ["roaming"] = "bottom" }, display, 3, new(x / width, 1), new(seed));
        using var sprites = new Sprites();
        using var frame = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(frame);
        using var title = new Font("Microsoft YaHei UI", 24, FontStyle.Bold, GraphicsUnit.Pixel);
        using var label = new Font("Microsoft YaHei UI", 17, FontStyle.Bold, GraphicsUnit.Pixel);
        using var note = new Font("Microsoft YaHei UI", 15, FontStyle.Regular, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(Color.FromArgb(66, 44, 33));
        using var muted = new SolidBrush(Color.FromArgb(125, 93, 70));
        using var stage = new SolidBrush(Color.FromArgb(255, 249, 236));
        using var rule = new Pen(Color.FromArgb(217, 195, 164));
        using var footing = new Pen(Color.FromArgb(210, 185, 150), 2);
        using var red = new SolidBrush(Color.FromArgb(188, 79, 74));
        using var paper = new SolidBrush(Color.FromArgb(255, 254, 248));
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var bird = Create(320, 55);
        var returningLine = ItemCatalog.Shared.ReplayLine("zh-CN", "sparrow", "sparrow/peek_return/3")!.Text;

        for (var i = 0; i < fps * 9; i++)
        {
            var t = (double)i / fps;
            if (i == 10) bird.Start("pet_happy", user: true);
            if (i == 25) bird.StartSparrowRetreat(335);
            if (i == fps * 4) bird = Create(265, 60);
            if (i == fps * 4 + 5) bird.Start("fly", user: true);
            if (i == fps * 7) bird = Create(305, 55);
            if (i == fps * 7 + 6) bird.Start("hop", user: true);
            bird.Tick(1d / fps, autonomous: false);

            g.Clear(Color.FromArgb(236, 221, 197));
            g.DrawString("栗栗 · 麻雀", title, ink, 27, 17);
            g.DrawString("BIRDBLOB  /  WINDOWS 预览", note, muted, 435, 27);
            g.FillRectangle(stage, 28, 60, 624, 258);
            g.DrawRectangle(rule, 28, 60, 624, 258);
            g.DrawLine(footing, 55, baseline + 1, 625, baseline + 1);

            var x = (int)MathF.Round(bird.Position.X);
            var y = baseline - (int)MathF.Round(display.Area.Bottom - 15 - bird.Position.Y);
            var clip = sprites.Definition("sparrow", bird.State);
            sprites.Draw(g, clip, Sprites.Frame(clip, bird.Elapsed), bird.Scale, x, y, bird.Facing, t);
            if (bird.State == "pet_happy" && i < 25)
            {
                const int unit = 4;
                var rows = new[] { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." };
                for (var row = 0; row < rows.Length; row++)
                for (var col = 0; col < rows[row].Length; col++)
                    if (rows[row][col] == '#') g.FillRectangle(red, x + 28 + col * unit, y - 161 + row * unit, unit, unit);
            }
            if (i > 25 && t < 4 && bird.State == "idle")
            {
                g.FillRectangle(paper, x - 33, 99, 225, 42);
                g.DrawRectangle(rule, x - 33, 99, 225, 42);
                Point[] tail = [new(x + 12, 140), new(x + 25, 140), new(x + 15, 150)];
                g.FillPolygon(paper, tail);
                g.DrawLines(rule, [tail[0], tail[2], tail[1]]);
                g.DrawString(returningLine, label, ink, x - 20, 109);
            }

            var caption = t switch
            {
                < 4 when i < 10 => "01   连点栗栗",
                < 4 when i < 25 => "01   第三下 · 摸摸",
                < 4 => "01   第六下 · 退一跳，再蹦回来",
                < 7 => "02   起飞 · 振翅 · 落地",
                _ => "03   连蹦两下，停下来歪头"
            };
            g.DrawString(caption, label, ink, 31, 331);
            frame.Save(Path.Combine(directory, $"frame-{i:D4}.png"), ImageFormat.Png);
        }
    }
}
