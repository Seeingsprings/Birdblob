using Birdblob.NativePrototype;
using System.Drawing.Imaging;

namespace Birdblob.Windows;

internal sealed class ItemWindow : Form
{
    private readonly Bitmap canvas;
    private readonly LayeredSurface surface;
    private readonly bool mousePassThrough;
    private readonly string kind;
    private readonly bool gift, shiny, draggable;
    private readonly int pixel, unit;
    private Point location;
    private bool painted, glint, disposed;

    internal event Action? CancelDrag;

    public ItemWindow(string kind, bool shiny, float dpi, bool top, Action? collect, bool draggable = false)
    {
        this.kind = kind; this.shiny = shiny;
        gift = collect is not null;
        this.draggable = draggable;
        mousePassThrough = !gift && !draggable;
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false; TopMost = top; AutoScaleMode = AutoScaleMode.None;
        unit = Math.Max(1, (int)Math.Round(dpi));
        pixel = Math.Max(1, (int)Math.Round(3 * dpi));
        ClientSize = new(pixel * 14, pixel * 14);
        canvas = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        surface = new LayeredSurface(canvas.Width, canvas.Height);
        if (collect is not null)
        {
            Cursor = Cursors.Hand;
            AccessibleName = "Birdblob gift";
            MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) collect(); };
        }
        if (draggable) Cursor = Cursors.Hand;
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x80000 | 0x8000000 | 0x80;
            if (mousePassThrough) p.ExStyle |= 0x20;
            return p;
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x21) { message.Result = 3; return; }
        if (message.Msg == 0x1f && draggable) CancelDrag?.Invoke(); // WM_CANCELMODE
        base.WndProc(ref message);
    }

    public void Present(PointF point, double clock)
    {
        var next = new Point((int)Math.Round(point.X) - canvas.Width / 2, (int)Math.Round(point.Y) - canvas.Height);
        var gleam = shiny && Math.Sin(clock * 4) > .4;
        var dirty = !painted || glint != gleam;
        if (!dirty && Visible && next == location) return;
        if (dirty)
        {
            using var graphics = Graphics.FromImage(canvas);
            graphics.Clear(Color.Transparent);
            ItemCatalog.Shared.Draw(graphics, kind, canvas.Width / 2, canvas.Height - 4 * unit, pixel);
            if (gift) Star(graphics, canvas.Width / 2, 5 * unit, unit);
            if (draggable) Star(graphics, canvas.Width / 2 - 10 * unit, 11 * unit, unit);
            if (gleam) Star(graphics, canvas.Width / 2 + 14 * unit, canvas.Height - 19 * unit, unit);
        }
        if (!Visible) { Location = next; Show(); }
        surface.Present(Handle, canvas, next, dirty);
        (painted, glint, location) = (true, gleam, next);
    }

    public static void Star(Graphics graphics, int x, int y, int size)
    {
        using var gold = new SolidBrush(Color.FromArgb(228, 199, 111));
        graphics.FillRectangle(gold, x - 2 * size, y, 5 * size, size);
        graphics.FillRectangle(gold, x, y - 2 * size, size, 5 * size);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed) { disposed = true; surface.Dispose(); canvas.Dispose(); }
        base.Dispose(disposing);
    }
}
