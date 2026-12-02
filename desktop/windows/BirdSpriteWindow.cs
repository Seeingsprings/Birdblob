using Birdblob.NativePrototype;
using System.ComponentModel;
using System.Drawing.Imaging;

namespace Birdblob.Windows;

internal sealed class BirdSpriteWindow : Form
{
    private readonly Sprites sprites;
    private readonly Bitmap canvas;
    private readonly Graphics graphics;
    private readonly LayeredSurface surface;
    private readonly bool bubbles;
    private readonly bool mousePassThrough;
    private readonly bool largeSpeech;
    private readonly int offsetY, offsetX;
    private (string, int, int, bool, bool, string?)? painted;
    private SpeechBubble? bubble;
    private string? presentedSpeech;
    private Point presentedAt, mouseOrigin;
    private PointF grabOffset;
    private bool grabbed, displaced, disposed, pettingGesture;
    private double speechUntil, speechProtectedUntil, heartUntil, noteUntil, lastPet, now;
    private int speechPriority;
    private string? speech, pendingSpeechId, speechChannel;
    public BirdMotion Motion { get; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string? Carried { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool PetMode { get; set; }
    public long Presents { get; private set; }
    public int Clicks { get; private set; }
    public int Drags { get; private set; }
    public int Cancellations { get; private set; }
    public bool GestureInProgress => grabbed;
    public bool PausesMotion => grabbed && !pettingGesture;
    public bool Speaking => speech is not null && speechUntil > now;
    internal bool HeartVisible => now < heartUntil;
    internal int SpeechPriority => speechPriority;
    internal string? CurrentSpeech => Speaking ? speech : null;
    internal bool InSpeechChannel(string channel) => Speaking && speechChannel == channel;
    public event Action<BirdSpriteWindow>? ActivatedBird, Repositioned, DragStarted, PettedBird;
    internal event Action<BirdSpriteWindow, Point>? ContextRequested;
    internal event Action<BirdSpriteWindow, string>? SpeechPresented;

    internal BirdSpriteWindow(BirdMotion motion, Sprites sprites, string name, bool bubbles, bool topmost, bool mousePassThrough, bool large = false)
    {
        Motion = motion;
        this.sprites = sprites;
        this.bubbles = bubbles;
        this.mousePassThrough = mousePassThrough;
        largeSpeech = large;
        offsetX = motion.Scale * 48;
        offsetY = motion.Scale * 86;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = topmost;
        ShowInTaskbar = false;
        Text = "Birdblob Preview · " + name;
        AccessibleName = name;
        ClientSize = new(motion.Scale * 96, motion.Scale * 96);
        Location = SpriteLocation();
        canvas = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
        graphics = Graphics.FromImage(canvas);
        surface = new LayeredSurface(canvas.Width, canvas.Height);

        MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            grabbed = true; displaced = false;
            pettingGesture = PetMode;
            mouseOrigin = Cursor.Position;
            grabOffset = new(Motion.Position.X - mouseOrigin.X, Motion.Position.Y - mouseOrigin.Y);
            Capture = true;
            if (pettingGesture) { lastPet = now; PettedBird?.Invoke(this); }
        };
        MouseMove += (_, _) =>
        {
            if (!grabbed) return;
            if (pettingGesture)
            {
                if (now - lastPet > .25) { lastPet = now; PettedBird?.Invoke(this); }
                return;
            }
            var cursor = Cursor.Position;
            if (!displaced && Math.Abs(cursor.X - mouseOrigin.X) + Math.Abs(cursor.Y - mouseOrigin.Y) <= 5 * Motion.Dpi) return;
            if (!displaced) DragStarted?.Invoke(this);
            displaced = true;
            Motion.Drag(new(cursor.X + grabOffset.X, cursor.Y + grabOffset.Y));
        };
        MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) FinishGesture(false); };
        MouseCaptureChanged += (_, _) => { if (!Capture) FinishGesture(true); };
        VisibleChanged += (_, _) =>
        {
            painted = null;
            if (!Visible) { FinishGesture(true); ClearSpeech(); }
        };
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= 0x80000 | 0x8000000 | 0x80;
            if (mousePassThrough) parameters.ExStyle |= 0x20; // WS_EX_TRANSPARENT on layered windows
            return parameters;
        }
    }
    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x21) { message.Result = 3; return; } // WM_MOUSEACTIVATE / MA_NOACTIVATE
        if (message.Msg == 0x1f) FinishGesture(true); // WM_CANCELMODE
        if (message.Msg == 0x7b && !mousePassThrough && ContextRequested is { } open) // WM_CONTEXTMENU
        {
            var packed = unchecked((int)message.LParam.ToInt64());
            var at = packed == -1 ? Point.Round(Motion.Position) :
                new Point(unchecked((short)packed), unchecked((short)(packed >> 16)));
            FinishGesture(true);
            // Let WinForms finish the right-button release and give up its mouse capture
            // before Windows begins tracking the menu.
            BeginInvoke(() => open(this, at));
            message.Result = 0;
            return;
        }
        base.WndProc(ref message);
    }

    public void FinishGesture(bool cancel)
    {
        if (!grabbed) return;
        grabbed = false;
        var wasPetting = pettingGesture;
        pettingGesture = false;
        Capture = false;
        if (displaced)
        {
            Motion.Release();
            Repositioned?.Invoke(this);
        }
        if (cancel) Cancellations++;
        else if (displaced) Drags++;
        else if (!wasPetting) { Clicks++; ActivatedBird?.Invoke(this); }
    }

    public bool Speak(string message, double seconds = 3, bool protect = false, int priority = 3, double minimum = 0,
        string? id = null, string? channel = null)
    {
        if (!bubbles || now < speechProtectedUntil || (Speaking && priority < speechPriority)) return false;
        speech = message;
        pendingSpeechId = id;
        speechChannel = channel;
        speechUntil = now + seconds;
        speechProtectedUntil = protect ? now + (minimum > 0 ? minimum : seconds) : 0;
        speechPriority = priority;
        return true;
    }

    public void ClearSpeech()
    {
        speech = pendingSpeechId = speechChannel = null;
        speechUntil = speechProtectedUntil = 0;
        CloseBubble();
    }
    public void Heart() => heartUntil = now + 1.5;
    internal void ClearHeart() => heartUntil = 0;
    public void Note() => noteUntil = now + .6;

    private Point SpriteLocation() => new((int)Math.Round(Motion.Position.X) - offsetX, (int)Math.Round(Motion.Position.Y) - offsetY);

    public void Render(double time)
    {
        if (!Visible) return;
        now = time;
        if (speech is not null && speechUntil <= time) speech = pendingSpeechId = speechChannel = null;
        var clip = sprites.Definition(Motion.Species, Motion.State);
        var frame = clip.Key == "coo" ? CooPhrase.Frame(Motion.Elapsed, Motion.LongCoo) : Sprites.Frame(clip, Motion.Elapsed);
        var heart = HeartVisible;
        var note = time < noteUntil;
        var key = (clip.Key, frame, Motion.Facing, heart, note, Carried);
        var location = SpriteLocation();
        var dirty = painted != key;
        if (!dirty && presentedAt == location) return;
        if (dirty)
        {
            graphics.Clear(Color.Transparent);
            sprites.Draw(graphics, clip, frame, Motion.Scale, offsetX, offsetY, Motion.Facing, time);
            if (Carried is { } item)
                ItemCatalog.Shared.Draw(graphics, item, offsetX + Motion.Facing * (Motion.Species == "gull" ? 26 : 25) * Motion.Scale,
                    offsetY - 34 * Motion.Scale, Math.Max(1, (int)Math.Round(2 * Motion.Dpi)));
            if (heart)
            {
                using var rose = new SolidBrush(Color.FromArgb(190, 86, 100));
                var unit = Math.Max(1, Motion.Scale);
                int x = offsetX - 4 * unit, y = offsetY - 47 * unit;
                graphics.FillRectangle(rose, x, y, 2 * unit, unit);
                graphics.FillRectangle(rose, x + 3 * unit, y, 2 * unit, unit);
                graphics.FillRectangle(rose, x, y + unit, 5 * unit, unit);
                graphics.FillRectangle(rose, x + unit, y + 2 * unit, 3 * unit, unit);
                graphics.FillRectangle(rose, x + 2 * unit, y + 3 * unit, unit, unit);
            }
            if (note)
            {
                using var ink = new SolidBrush(Color.FromArgb(139, 129, 124));
                var unit = Math.Max(1, Motion.Scale / 2);
                var x = offsetX + 9 * Motion.Scale; var y = offsetY - 49 * Motion.Scale;
                graphics.FillRectangle(ink, x + 2 * unit, y, unit, 4 * unit);
                graphics.FillRectangle(ink, x + 3 * unit, y + unit, unit, unit);
                graphics.FillRectangle(ink, x, y + 3 * unit, 2 * unit, 2 * unit);
            }
        }
        surface.Present(Handle, canvas, location, dirty);
        (presentedAt, painted) = (location, key);
        Presents++;
    }

    public void SaveFrame(string filename) => canvas.Save(filename, ImageFormat.Png);

    internal void PresentSpeech(double time, List<Rectangle> occupied)
    {
        if (!Visible || speech is null || speechUntil <= time) { CloseBubble(); return; }
        if (presentedSpeech != speech || bubble is null)
        {
            CloseBubble(); presentedSpeech = speech;
            bubble = new(speech, Motion.Dpi, largeSpeech, TopMost);
        }
        var height = 58d;
        if (Motion.Species == "heron" && Motion.State.StartsWith("neck_", StringComparison.Ordinal))
        {
            var peak = Motion.State.Contains("super") ? 86 : 81;
            var p = Math.Clamp(Motion.Elapsed / (Motion.State == "neck_super_retract" ? 11d / 8 : 1.15), 0, 1);
            var ease = p * p * (3 - 2 * p);
            height = Motion.State.EndsWith("hold") ? peak : Motion.State.EndsWith("retract") ?
                peak - (peak - height) * ease : height + (peak - height) * ease;
        }
        var head = Point.Round(new PointF(Motion.Position.X + Motion.Facing * Motion.Scale * 6,
            Motion.Position.Y - (float)height * Motion.Scale));
        occupied.Add(bubble.Present(head, Motion.Area, occupied));
        if (pendingSpeechId is { } id)
        {
            pendingSpeechId = null;
            SpeechPresented?.Invoke(this, id);
        }
    }

    private void CloseBubble() { bubble?.Dispose(); bubble = null; presentedSpeech = null; }
    internal void SaveSpeechFrame(string filename) => bubble?.SaveFrame(filename);

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            FinishGesture(true);
            surface.Dispose();
            graphics.Dispose();
            canvas.Dispose();
            CloseBubble();
        }
        base.Dispose(disposing);
    }
}
