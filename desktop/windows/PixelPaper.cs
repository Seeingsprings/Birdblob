using System.ComponentModel;

namespace Birdblob.Windows;

internal enum PaperIcon
{
    None, Add, Remove, Bird, House, Shelf, Feed, Pet, Call, More, Recall, Book, Settings, Sparkle, Perch, Leaf, ChevronDown, Check, Hat
}

internal static class PixelPaper
{
    internal static readonly Color Cream = Color.FromArgb(247, 241, 226),
        Sheet = Color.FromArgb(255, 250, 237), Rail = Color.FromArgb(241, 239, 220),
        Ink = Color.FromArgb(35, 60, 47), Muted = Color.FromArgb(75, 94, 76),
        Outline = Color.FromArgb(143, 150, 119), Line = Color.FromArgb(200, 199, 173),
        Sage = Color.FromArgb(221, 231, 205), Active = Color.FromArgb(200, 218, 181),
        Shadow = Color.FromArgb(218, 210, 187), DarkSage = Color.FromArgb(136, 153, 111),
        Warm = Color.FromArgb(165, 124, 67), Disabled = Color.FromArgb(106, 112, 90),
        Rust = Color.FromArgb(126, 73, 54);

    private const TextFormatFlags TextMetrics = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
    internal const TextFormatFlags OneLine = TextMetrics | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;

    internal static int TextWidth(string value, Font font) =>
        TextRenderer.MeasureText(value, font, new Size(int.MaxValue, int.MaxValue), TextMetrics).Width;

    private static string[] Shape(PaperIcon icon) => icon switch
    {
        PaperIcon.Add => ["...........", "....###....", ".....#.....", ".....#.....", ".#...#...#.", ".#########.", ".#...#...#.", ".....#.....", ".....#.....", "....###...."],
        PaperIcon.Remove => ["...........", "...........", "...........", "...........", ".#.......#.", ".#########.", ".#.......#."],
        PaperIcon.Bird => ["......##...", ".....####..", "....###.##.", "....#######", "#..######..", ".########..", "..######...", "...#####...", ".....#.#...", ".....#.##.."],
        PaperIcon.House => [".....#.....", "....###....", "...##.##...", "..##...##..", ".##..#..##.", "##.......##", ".#..###..#.", ".#..#.#..#.", ".#..#.#..#.", ".#########."],
        PaperIcon.Shelf => [".....#.....", "....#.#....", "...#...#...", "....#.#....", ".....#.....", ".#.......#.", ".#########.", "..#.....#..", "..#.....#..", "..#######.."],
        PaperIcon.Feed => ["....#......", ".......#...", "..#........", ".....#.....", "...........", "###########", "#.........#", ".#.......#.", "..#.....#..", "...#####..."],
        PaperIcon.Pet => ["...........", ".###.###...", "##.###.##..", "#.......#..", "#.......#..", ".#.....#...", "..#...#....", "...#.#.....", "....#......"],
        PaperIcon.Call => ["...........", "....#...#..", "...##....#.", ".####.#...#", ".#.##..#..#", ".#.##..#..#", ".####.#...#", "...##....#.", "....#...#.."],
        PaperIcon.More => ["...........", "...........", "...........", "...........", ".##.##.##..", ".##.##.##.."],
        PaperIcon.Recall => ["...........", "...####....", "..#....##..", ".#......##.", ".#.......#.", ".#.......#.", "..#........", "...##.#....", "...####....", "......#...."],
        PaperIcon.Book => ["...........", ".###...###.", "#...#.#...#", "#....#....#", "#....#....#", "#....#....#", "#....#....#", "####.#.####", "....###...."],
        PaperIcon.Settings => ["....###....", "..#.#.#.#..", ".##.....##.", "..#..#..#..", "###.#.#.###", "..#..#..#..", ".##.....##.", "..#.#.#.#..", "....###...."],
        PaperIcon.Sparkle => [".....#.....", ".....#...#.", "....###.###", "...#.#...#.", ".#######...", "...#.#.....", "....###....", ".....#.....", ".....#....."],
        PaperIcon.Perch => ["...........", ".#.........", "..#........", "...#...#...", "....#.#....", ".#########.", "....#....#.", "....#......", "....#......"],
        PaperIcon.Leaf => ["........###", "......##..#", "....##...#.", "...#....#..", "..#...##...", "..#.##.....", "..##.......", ".#.........", "#.........."],
        PaperIcon.ChevronDown => [".......", "#.....#", ".#...#.", "..#.#..", "...#..."],
        PaperIcon.Check => ["...........", "...........", ".........#.", "........##.", ".......##..", ".#....##...", ".##..##....", "..####.....", "...##......"],
        PaperIcon.Hat => ["...###.....", "..#...#....", "..#....#...", ".##.....#..", "##.#....#..", "....#....#.", "...#######.", "...#.....#.", "...#######."],
        _ => []
    };

    internal static void Glyph(Graphics g, PaperIcon icon, int x, int y, int pixel, Color color)
    {
        if (icon == PaperIcon.None) return;
        using var ink = new SolidBrush(color);
        var shape = Shape(icon);
        for (var row = 0; row < shape.Length; row++)
        for (var column = 0; column < shape[row].Length; column++)
            if (shape[row][column] == '#') g.FillRectangle(ink, x + column * pixel, y + row * pixel, pixel, pixel);
    }

    internal static void Fill(Graphics g, Rectangle r, Color color)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, r);
    }

    internal static void Frame(Graphics g, Rectangle r, Color color, int px)
    {
        if (r.Width < 2 * px || r.Height < 2 * px) return;
        using var brush = new SolidBrush(color);
        g.FillRectangle(brush, r.X + px, r.Y, r.Width - 2 * px, px);
        g.FillRectangle(brush, r.X + px, r.Bottom - px, r.Width - 2 * px, px);
        g.FillRectangle(brush, r.X, r.Y + px, px, r.Height - 2 * px);
        g.FillRectangle(brush, r.Right - px, r.Y + px, px, r.Height - 2 * px);
    }

    internal static void Card(Graphics g, Rectangle r, Color fill, Color border, int px, bool raised = false)
    {
        if (r.Width < 4 * px || r.Height < 4 * px) return;
        if (raised) Fill(g, new(r.X + 2 * px, r.Y + 3 * px, r.Width - px, r.Height - px), Shadow);
        Fill(g, new(r.X + px, r.Y, r.Width - 2 * px, r.Height), fill);
        Fill(g, new(r.X, r.Y + px, r.Width, r.Height - 2 * px), fill);
        Frame(g, r, border, px);
    }

    internal static void Rule(Graphics g, int x, int y, int width, int px, Color line) =>
        Fill(g, new(x, y, width, px), line);
}

internal sealed class PaperButton(PaperIcon icon, PaperButton.Kind kind) : Button
{
    internal enum Kind { Quiet, Accent, Primary, Tab, Destructive }
    private bool hover, held, selected;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool Selected
    {
        get => selected;
        set { if (selected == value) return; selected = value; Invalidate(); }
    }

    private int P(int n) => PixelUi.Px(this, n);
    private bool HasMenu => Text.EndsWith(" ▾", StringComparison.Ordinal);
    internal int DesignWidth(int min = 52) => Math.Max(P(min),
        PixelPaper.TextWidth(HasMenu ? Text[..^2] : Text, Font)
        + P(23 + (icon == PaperIcon.None ? 0 : kind == Kind.Primary ? 22 : 18) + (HasMenu ? 14 : 0)));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var px = Math.Max(1, P(1));
        g.Clear(Parent?.BackColor ?? PixelPaper.Cream);
        var primary = kind == Kind.Primary;
        var tab = kind == Kind.Tab;
        var green = primary || selected || kind == Kind.Accent;
        var fill = !Enabled ? PixelPaper.Rail : held ? PixelPaper.Active : hover
            ? (green ? PixelPaper.Active : PixelPaper.Sage) : primary ? PixelPaper.Active : green ? PixelPaper.Sage : PixelPaper.Sheet;
        var line = Enabled && green ? PixelPaper.Outline : PixelPaper.Line;
        var rect = new Rectangle(0, held && primary ? px : 0, Width - (primary ? 2 * px : 0),
            Height - (primary ? 3 * px : 0));
        if (!tab || green || hover)
            PixelPaper.Card(g, rect, fill, line, px, raised: primary && Enabled && !held);
        if (tab && selected)
            PixelPaper.Rule(g, px, rect.Bottom - 2 * px, rect.Width - 2 * px, px, PixelPaper.DarkSage);
        var color = !Enabled ? PixelPaper.Disabled : kind == Kind.Destructive ? PixelPaper.Rust : PixelPaper.Ink;
        var center = rect.Y + rect.Height / 2;
        var x = P(10);
        if (icon != PaperIcon.None)
        {
            var glyphPixel = Math.Max(1, P(1));
            var glyphY = center - 5 * glyphPixel;
            if (primary)
                PixelPaper.Card(g, new(x - P(2), center - P(9), P(17), P(18)), PixelPaper.Sheet, PixelPaper.Outline, px);
            PixelPaper.Glyph(g, icon, x + (primary ? P(1) : 0), glyphY, glyphPixel, color);
            x += P(primary ? 22 : 18);
        }
        var edge = rect.Right - P(9);
        if (HasMenu)
        {
            PixelPaper.Glyph(g, PaperIcon.ChevronDown, edge - P(7), center - P(3), px, color);
            edge -= P(12);
        }
        TextRenderer.DrawText(g, HasMenu ? Text[..^2] : Text, Font, Rectangle.FromLTRB(x, rect.Top, Math.Max(x, edge), rect.Bottom),
            color, PixelPaper.OneLine);
        if (Focused && ShowFocusCues)
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(rect, -P(3), -P(3)), color, fill);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = held = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); held = e.Button == MouseButtons.Left; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); held = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) { held = false; Invalidate(); } }
}
