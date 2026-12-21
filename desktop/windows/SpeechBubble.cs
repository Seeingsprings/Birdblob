using Birdblob.NativePrototype;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace Birdblob.Windows;

internal sealed class SpeechBubble(string text, float dpi, bool large, bool top, bool wrapped = false) : Form
{
    private readonly Font font = new("Microsoft YaHei UI", (large ? 14.5f : 13) * dpi, GraphicsUnit.Pixel);
    private Bitmap? bitmap;
    private LayeredSurface? surface;
    private BubbleLine line;
    private Font? emojiFont;
    private (string Icon, string Words, float Width, float Height)[]? paragraphs;
    private Rectangle previous;
    private int previousTail = int.MinValue;
    private bool previousAbove;
    private bool disposed;
    private readonly string text = text;
    private int Pad => Math.Max(6, (int)Math.Round(15 * dpi));
    private int Tail => Math.Max(5, (int)Math.Round(9 * dpi));
    private const int Edge = 4;
    internal readonly record struct BubbleLine(string Text, Size Size);

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= 0x080800a0; return p; }
    }

    private BubbleLine Preferred(Rectangle area) => wrapped
        ? FitWrapped(text, font, area.Size, Pad, Tail, dpi) : FitLine(text, font, area.Size, Pad, Tail, dpi);

    private BubbleLine MeasureBubble(Rectangle area)
    {
        if (!wrapped) return Preferred(area);
        var parts = text.Split('\n').Select(ContextGreetings.SplitIcon).ToArray();
        if (parts.All(part => part.Icon.Length == 0)) return Preferred(area);
        using var scratch = new Bitmap(1, 1);
        using var g = Graphics.FromImage(scratch);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var format = WrappedFormat();
        var max = Math.Max(1, Math.Min(area.Width - 2 * Edge, (int)Math.Round(420 * dpi)));
        var iconSpace = font.Size + 6 * dpi;
        var side = 4 + 2 * Pad;
        if (max - side - iconSpace < 10 * dpi) return Preferred(area);
        var partsWithSizes = parts.Select(part =>
        {
            var indent = part.Icon.Length == 0 ? 0 : iconSpace;
            var room = new SizeF(max - side - indent, area.Height);
            var size = g.MeasureString(part.Words, font, room, format, out var fit, out _);
            return (part.Icon, part.Words, Width: Math.Min(room.Width, size.Width) + indent, size.Height, Fits: fit == part.Words.Length);
        }).ToArray();
        var height = partsWithSizes.Sum(part => part.Height) + (parts.Length - 1) * 4 * dpi + MathF.Ceiling(13 * dpi) + Tail + 5;
        if (height > area.Height - 2 * Edge || partsWithSizes.Any(part => !part.Fits)) return Preferred(area);
        paragraphs = partsWithSizes.Select(part => (part.Icon, part.Words, part.Width, part.Height)).ToArray();
        emojiFont = new("Segoe UI Emoji", font.Size, GraphicsUnit.Pixel);
        return new(text, new(Math.Min(max, (int)Math.Ceiling(partsWithSizes.Max(part => part.Width) + 2 * dpi) + side),
            (int)Math.Ceiling(height)));
    }

    internal static BubbleLine FitWrapped(string text, Font font, Size area, int pad, int tail, float dpi)
    {
        var width = Math.Max(1, Math.Min(area.Width - 2 * Edge, (int)Math.Round(420 * dpi)));
        var padding = (int)Math.Ceiling(13 * dpi) + tail + 5;
        var available = Math.Max(1, area.Height - 2 * Edge);
        using var scratch = new Bitmap(1, 1);
        using var g = Graphics.FromImage(scratch);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var format = WrappedFormat();
        // Use the same width in measurement and paint, including the bubble border.
        var room = new SizeF(Math.Max(1, width - 4 - 2 * pad), available);
        var measured = g.MeasureString(text, font, room, format, out var fit, out _);
        var height = Math.Min(available, (int)Math.Ceiling(measured.Height) + padding);
        if (fit < text.Length || measured.Height + padding > available)
        {
            // Only exceptionally short desktop work areas need an ellipsis.
            room.Height = Math.Max(1, available - padding);
            g.MeasureString(text, font, room, format, out fit, out _);
            var end = StringInfo.ParseCombiningCharacters(text).LastOrDefault(offset => offset < fit);
            text = text[..end].TrimEnd() + "…";
        }
        return new(text, new Size(width, height));
    }

    private static StringFormat WrappedFormat() => new(StringFormat.GenericDefault) { Trimming = StringTrimming.None };

    internal static BubbleLine FitLine(string value, Font font, Size area, int pad, int tail, float dpi)
    {
        var display = string.Join(' ', value.Split(['\r', '\n', '\t', '\u0085', '\u2028', '\u2029'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        var max = Math.Max(1, area.Width - 2 * Edge);
        var padding = pad * 2 + 8;
        var room = Math.Max(0, max - padding);
        using var scratch = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(scratch);
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using var format = SingleLineFormat();
        float Width(string s) => graphics.MeasureString(s, font, PointF.Empty, format).Width;
        var width = Width(display);
        if (width > room)
        {
            const string ellipsis = "…";
            var starts = StringInfo.ParseCombiningCharacters(display);
            var lo = 0;
            var hi = starts.Length - 1;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (Width(display[..starts[mid]] + ellipsis) <= room) lo = mid;
                else hi = mid - 1;
            }
            display = Width(ellipsis) > room || starts.Length == 0 ? "" : display[..starts[lo]].TrimEnd() + ellipsis;
            width = Width(display);
        }
        var height = (int)Math.Ceiling(font.GetHeight(graphics)) + (int)Math.Ceiling(13 * dpi) + tail + 4;
        return new(display, new Size(
            Math.Min(max, Math.Max((int)Math.Ceiling(72 * dpi), (int)Math.Ceiling(width) + padding)),
            Math.Min(Math.Max(1, area.Height - 2 * Edge), height)));
    }

    private static StringFormat SingleLineFormat()
    {
        var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags &= ~StringFormatFlags.NoClip;
        format.FormatFlags |= StringFormatFlags.NoWrap;
        format.Trimming = StringTrimming.None;
        return format;
    }

    internal Rectangle Present(Point head, Rectangle area, List<Rectangle> used) =>
        Present(head, area, used, null)!.Value;

    internal Rectangle? Present(Point head, Rectangle area, List<Rectangle> used, Rectangle? keepClear)
    {
        if (bitmap is null) line = MeasureBubble(area);
        var size = line.Size;
        if (FindPosition(head, area, size, used, keepClear) is not { } position) return null;
        var above = position.Top + size.Height / 2 < head.Y;
        var tailX = Math.Clamp(head.X - position.X, Math.Min(Tail * 2, size.Width / 2), Math.Max(size.Width - Tail * 2, size.Width / 2));
        if (bitmap is null)
        {
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None; ShowInTaskbar = false; TopMost = top; ClientSize = size;
            AccessibleName = text;
            bitmap = new(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            surface = new(size.Width, size.Height);
        }
        var dirty = tailX != previousTail || previousAbove != above;
        if (dirty)
        {
            using var g = Graphics.FromImage(bitmap);
            g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var body = new RectangleF(2, above ? 2 : Tail, Math.Max(1, size.Width - 4), Math.Max(1, size.Height - Tail - 3));
            var rim = above ? body.Bottom : body.Top;
            using var path = new GraphicsPath();
            var d = Math.Min(14 * dpi, body.Height / 2);
            path.AddArc(body.Left, body.Top, d, d, 180, 90);
            if (!above) AddTail(body.Top);
            path.AddArc(body.Right - d, body.Top, d, d, 270, 90);
            path.AddArc(body.Right - d, body.Bottom - d, d, d, 0, 90);
            if (above) AddTail(body.Bottom);
            path.AddArc(body.Left, body.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            using var cream = new SolidBrush(Color.FromArgb(255, 248, 231));
            using var border = new Pen(PixelUi.Ink, Math.Max(1, 1.5f * dpi));
            g.FillPath(cream, path); g.DrawPath(border, path);
            using var ink = new SolidBrush(PixelUi.Ink);
            using var format = wrapped ? WrappedFormat() : SingleLineFormat();
            format.Alignment = StringAlignment.Center; format.LineAlignment = StringAlignment.Center;
            var textRoom = RectangleF.Inflate(body, -Pad, -1);
            if (paragraphs is { } layout)
            {
                var gap = 4 * dpi;
                var y = textRoom.Y + (textRoom.Height - layout.Sum(part => part.Height) - (layout.Length - 1) * gap) / 2;
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Near;
                foreach (var part in layout)
                {
                    var x = textRoom.X;
                    if (part.Icon.Length > 0)
                    {
                        g.DrawString(part.Icon, emojiFont!, ink, new PointF(x, y));
                        x += font.Size + 6 * dpi;
                    }
                    g.DrawString(part.Words, font, ink, new RectangleF(x, y, textRoom.Right - x, part.Height + 1), format);
                    y += part.Height + gap;
                }
            }
            else if (line.Text.Length > 0) g.DrawString(line.Text, font, ink, textRoom, format);
            void AddTail(float y)
            {
                var sign = above ? -1 : 1;
                path.AddBezier(tailX - sign * Tail / 2f, y, tailX - sign * Tail / 3f, y,
                    tailX - sign * Tail / 4f, y + (above ? Tail - 2 : 2 - Tail),
                    tailX + sign * Tail / 3f, y + (above ? Tail - 2 : 2 - Tail));
                path.AddLine(tailX + sign * Tail / 3f, y + (above ? Tail - 2 : 2 - Tail), tailX + sign * Tail / 2f, rim);
            }
        }
        if (!Visible) { Location = position.Location; Show(); }
        if (dirty || previous != position) surface!.Present(Handle, bitmap, position.Location, dirty);
        (previous, previousTail, previousAbove) = (position, tailX, above);
        return position;
    }

    internal static Rectangle Place(Point head, Rectangle area, Size size, IReadOnlyList<Rectangle> used) =>
        FindPosition(head, area, size, used, null)!.Value;

    internal static Rectangle? FindPosition(Point head, Rectangle area, Size size, IReadOnlyList<Rectangle> used, Rectangle? keepClear)
    {
        int x0 = area.Left + Edge, y0 = area.Top + Edge;
        int x1 = Math.Max(x0, area.Right - size.Width - Edge), y1 = Math.Max(y0, area.Bottom - size.Height - Edge);
        var ideal = new Point(Math.Clamp(head.X - size.Width / 2, x0, x1), Math.Clamp(head.Y - size.Height - 6, y0, y1));
        if (used.Count == 0 && keepClear is null) return new(ideal, size);
        Rectangle? best = null;
        Span<int> xs = stackalloc int[17], ys = stackalloc int[18];
        xs[0] = ideal.X; xs[1] = x0; xs[2] = x1;
        ys[0] = ideal.Y; ys[1] = head.Y + 9; ys[2] = y0; ys[3] = y1;
        var n = Math.Min(6, used.Count);
        for (var i = 0; i < n; i++)
        {
            var r = used[i];
            xs[3 + i * 2] = r.Left - size.Width - 6; xs[4 + i * 2] = r.Right + 6;
            ys[4 + i * 2] = r.Top - size.Height - 6; ys[5 + i * 2] = r.Bottom + 6;
        }
        var count = n;
        if (keepClear is { } guard)
        {
            xs[3 + count * 2] = guard.Left - size.Width - 6; xs[4 + count * 2] = guard.Right + 6;
            ys[4 + count * 2] = guard.Top - size.Height - 6; ys[5 + count * 2] = guard.Bottom + 6;
            count++;
        }
        long score = long.MaxValue;
        foreach (var x in xs[..(3 + 2 * count)]) foreach (var y in ys[..(4 + 2 * count)])
        {
            var rect = new Rectangle(Math.Clamp(x, x0, x1), Math.Clamp(y, y0, y1), size.Width, size.Height);
            if (keepClear is { } blocked && (rect.IntersectsWith(blocked) ||
                !Rectangle.Inflate(rect, size.Height, size.Height).Contains(head))) continue;
            long dx = rect.X - ideal.X, dy = rect.Y - ideal.Y, penalty = dx * dx + dy * dy;
            for (var i = 0; i < n; i++)
            {
                var overlap = Rectangle.Intersect(Rectangle.Inflate(rect, 2, 2), used[i]);
                if (overlap.Width > 0 && overlap.Height > 0) penalty += 100000000 + (long)overlap.Width * overlap.Height;
            }
            if (penalty < score) { best = rect; score = penalty; }
        }
        return best;
    }

    internal void SaveFrame(string filename) => bitmap?.Save(filename, ImageFormat.Png);

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed) { disposed = true; font.Dispose(); emojiFont?.Dispose(); surface?.Dispose(); bitmap?.Dispose(); }
        base.Dispose(disposing);
    }
}
