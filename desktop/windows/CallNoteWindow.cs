using Birdblob.NativePrototype;
using System.Drawing.Imaging;

namespace Birdblob.Windows;

// A separate click-through layer keeps the bird's clickable silhouette unchanged.
internal sealed class CallNoteWindow : Form
{
    internal const double Duration = .6;
    private readonly Bitmap canvas;
    private readonly LayeredSurface surface;
    private readonly int unit;
    private int previousPhase = -1;
    private Point previousPosition;

    internal CallNoteWindow(int scale, bool topmost)
    {
        unit = Math.Max(1, scale / 2);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = topmost;
        ClientSize = new(7 * unit, 8 * unit);
        canvas = new(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        surface = new(canvas.Width, canvas.Height);
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get { var p = base.CreateParams; p.ExStyle |= 0x080800a0; return p; }
    }

    internal void Present(BirdMotion bird, double elapsed)
    {
        const int phases = 10;
        var phase = Math.Clamp((int)(elapsed / Duration * phases), 0, phases - 1);
        var area = bird.Area;
        var x = (int)Math.Round(bird.Position.X) + bird.Facing * (15 * bird.Scale + phase / 3) - canvas.Width / 2;
        var y = (int)Math.Round(bird.Position.Y) - (45 + phase) * bird.Scale;
        var position = new Point(Math.Clamp(x, area.Left, Math.Max(area.Left, area.Right - canvas.Width)),
            Math.Clamp(y, area.Top, Math.Max(area.Top, area.Bottom - canvas.Height)));
        var dirty = previousPhase != phase;
        if (Visible && !dirty && previousPosition == position) return;
        if (dirty)
        {
            using var g = Graphics.FromImage(canvas);
            g.Clear(Color.Transparent);
            var alpha = phase < 6 ? 255 : 255 - (phase - 5) * 47;
            Draw(g, Color.FromArgb(alpha, 255, 243, 215), 0, 0, 1);
            Draw(g, Color.FromArgb(alpha, 126, 84, 111), unit, unit, 0);
        }
        if (!Visible) { Location = position; Show(); }
        surface.Present(Handle, canvas, position, dirty);
        (previousPhase, previousPosition) = (phase, position);
    }

    private void Draw(Graphics g, Color color, int x, int y, int border)
    {
        using var ink = new SolidBrush(color);
        g.FillRectangle(ink, x + 2 * unit, y, unit * (1 + border * 2), unit * (5 + border * 2));
        g.FillRectangle(ink, x + 3 * unit, y + unit, unit * (2 + border * 2), unit * (1 + border * 2));
        g.FillRectangle(ink, x, y + 4 * unit, unit * (3 + border * 2), unit * (2 + border * 2));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed) { surface.Dispose(); canvas.Dispose(); }
        base.Dispose(disposing);
    }
}
