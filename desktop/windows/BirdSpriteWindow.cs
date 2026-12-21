using Birdblob.NativePrototype;
using System.ComponentModel;
using System.Drawing.Imaging;

namespace Birdblob.Windows;

internal enum PetFeedback { Start, Repeat, Delight, TripleTap, DelightSpeech }

internal sealed class BirdSpriteWindow : Form
{
    private const double PetRepeatInterval = 1.2;
    private const double PetDelightDelay = 3;
    private const double PetClickMaxDuration = .5, PetClickBurstWindow = 3;
    private readonly Sprites sprites;
    private readonly Bitmap canvas;
    private readonly Graphics graphics;
    private readonly LayeredSurface surface;
    private readonly bool bubbles;
    private readonly bool mousePassThrough;
    private readonly bool largeSpeech;
    private readonly int offsetY, offsetX;
    private (string Pose, int Frame, int Facing, bool Heart, string? Carried, bool Hat)? painted;
    private CallNoteWindow? callNote;
    private double? noteStarted;
    private SpeechBubble? bubble;
    private string? presentedSpeech;
    private Point presentedAt, mouseOrigin, petPointer;
    private PointF grabOffset;
    private bool grabbed, displaced, disposed, pettingGesture, petMode;
    private bool petDelighted, petReplyPending, petClickCandidate;
    private double? petContactSince;
    private int petClickCount;
    private double petFirstClickAt, petPressAt;
    private double speechUntil, speechProtectedUntil, heartUntil, nextPetFeedback, now;
    private int speechPriority;
    private string? speech, pendingSpeechId, speechChannel;
    private bool speechWrapped, presentedWrapped, christmasSpeech;
    public BirdMotion Motion { get; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string? Carried { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool PetMode
    {
        get => petMode;
        set
        {
            if (petMode == value) return;
            FinishGesture(true);
            CancelPetReply();
            petClickCount = 0;
            petMode = value;
            UpdatePetCursor(Cursor.Position);
        }
    }
    public long Presents { get; private set; }
    public int Clicks { get; private set; }
    public int Drags { get; private set; }
    public int Cancellations { get; private set; }
    public bool GestureInProgress => grabbed;
    public bool PausesMotion => grabbed && (!pettingGesture || Motion.State != "pet_happy");
    public bool Speaking => speech is not null && speechUntil > now;
    internal bool HeartVisible => now < heartUntil;
    internal bool CallNoteVisible => callNote?.Visible == true;
    internal int SpeechPriority => speechPriority;
    internal string? CurrentSpeech => Speaking ? speech : null;
    internal bool InSpeechChannel(string channel) => Speaking && speechChannel == channel;
    internal bool HasPresented(string channel) => InSpeechChannel(channel) && pendingSpeechId is null;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal CaretIdentity? CaretRetreat { get; set; }
    internal int BodyWidth => sprites.IdleWidth(Motion.Species, now) * Motion.Scale;
    internal bool ChristmasGreetingAt(double time) => Visible && christmasSpeech && speech is not null && speechUntil > time;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool GreetingHat { get; set; }
    public event Action<BirdSpriteWindow>? ActivatedBird, Repositioned, DragStarted;
    internal event Action<BirdSpriteWindow, PetFeedback>? PettedBird;
    internal event Action<BirdSpriteWindow, Point>? ContextRequested;
    internal event Action<BirdSpriteWindow, string>? SpeechPresented;

    internal BirdSpriteWindow(BirdMotion motion, Sprites sprites, string name, bool bubbles, bool topmost, bool mousePassThrough, bool large = false)
    {
        Motion = motion;
        this.sprites = sprites;
        this.bubbles = bubbles;
        this.mousePassThrough = mousePassThrough;
        largeSpeech = large;
        var headroom = BirdOutfits.Headroom(motion.Species);
        offsetX = motion.Scale * 48;
        offsetY = motion.Scale * (86 + headroom);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        Cursor = Cursors.Hand;
        TopMost = topmost;
        ShowInTaskbar = false;
        Text = "Birdblob Preview · " + name;
        AccessibleName = name;
        ClientSize = new(motion.Scale * 96, motion.Scale * (96 + headroom));
        Location = SpriteLocation();
        surface = new LayeredSurface(ClientSize.Width, ClientSize.Height);
        canvas = surface.CreateCanvas();
        graphics = Graphics.FromImage(canvas);

        MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            var pointer = PointToScreen(e.Location);
            if (PetMode && !OnBody(pointer)) return;
            grabbed = true; displaced = false;
            pettingGesture = PetMode;
            mouseOrigin = pointer;
            grabOffset = new(Motion.Position.X - mouseOrigin.X, Motion.Position.Y - mouseOrigin.Y);
            Capture = true;
            if (pettingGesture)
            {
                petPointer = pointer;
                petContactSince = petPressAt = now;
                petClickCandidate = true;
                petDelighted = petReplyPending = false;
                nextPetFeedback = now + PetRepeatInterval;
                PettedBird?.Invoke(this, PetFeedback.Start);
            }
        };
        MouseMove += (_, e) =>
        {
            var cursor = PointToScreen(e.Location);
            if (PetMode) UpdatePetCursor(cursor);
            if (!grabbed) return;
            if (pettingGesture) { TrackPetContact(cursor); return; }
            if (!displaced && Math.Abs(cursor.X - mouseOrigin.X) + Math.Abs(cursor.Y - mouseOrigin.Y) <= 5 * Motion.Dpi) return;
            if (!displaced) DragStarted?.Invoke(this);
            displaced = true;
            Motion.Drag(new(cursor.X + grabOffset.X, cursor.Y + grabOffset.Y));
        };
        MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            if (pettingGesture) TrackPetContact(PointToScreen(e.Location));
            FinishGesture(false);
        };
        MouseCaptureChanged += (_, _) => { if (!Capture) FinishGesture(true); };
        VisibleChanged += (_, _) =>
        {
            painted = null;
            if (!Visible) { FinishGesture(true); CancelPetReply(); petClickCount = 0; ClearSpeech(); ClearCallNote(); }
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
        if (cancel) CancelPetReply();
        grabbed = false;
        var wasPetting = pettingGesture;
        pettingGesture = false;
        petContactSince = null;
        Capture = false;
        if (displaced)
        {
            Motion.Release();
            Repositioned?.Invoke(this);
        }
        if (cancel) Cancellations++;
        else if (displaced) Drags++;
        else if (!wasPetting) { Clicks++; ActivatedBird?.Invoke(this); }
        if (wasPetting)
        {
            if (cancel || !petClickCandidate || now - petPressAt > PetClickMaxDuration)
                petClickCount = 0;
            else
                CountPetClick();
        }
    }

    private void CountPetClick()
    {
        if (now - petFirstClickAt > PetClickBurstWindow) petClickCount = 0;
        if (petClickCount == 0) petFirstClickAt = now;
        if (++petClickCount != 3) return;
        petClickCount = 0;
        PettedBird?.Invoke(this, PetFeedback.TripleTap);
    }

    internal void CancelPetReply() => petReplyPending = false;

    private void TrackPetContact(Point pointer)
    {
        petPointer = pointer;
        if (!OnBody(pointer))
        {
            petClickCandidate = false;
            petContactSince = null;
            CancelPetReply();
        }
        else if (petContactSince is null)
        {
            petContactSince = now;
            nextPetFeedback = now;
        }
    }

    private void AdvancePetFeedback()
    {
        if (pettingGesture)
        {
            TrackPetContact(petPointer);
            if (petContactSince is { } since)
            {
                if (!petDelighted && now - since >= PetDelightDelay)
                {
                    petDelighted = petReplyPending = true;
                    nextPetFeedback = now + PetRepeatInterval;
                    PettedBird?.Invoke(this, PetFeedback.Delight);
                }
                else if (now >= nextPetFeedback && (petDelighted || now - since <= PetDelightDelay - .32))
                {
                    nextPetFeedback = now + PetRepeatInterval;
                    PettedBird?.Invoke(this, PetFeedback.Repeat);
                }
            }
        }
        if (!petReplyPending || Speaking) return;
        petReplyPending = false;
        PettedBird?.Invoke(this, PetFeedback.DelightSpeech);
    }

    private void UpdatePetCursor(Point pointer)
    {
        var cursor = !PetMode ? Cursors.Hand : OnBody(pointer) ? sprites.Palm(Motion.Dpi) : Cursors.Arrow;
        if (Cursor != cursor) Cursor = cursor;
    }

    internal bool OnBody(Point screen) => NearBody(screen, 0);

    internal bool NearBody(Point screen, int radius)
    {
        if (!Visible || painted is not { } pose) return false;
        var (key, frame, facing, _, _, _) = pose;
        var clip = sprites.Definition(Motion.Species, key);
        var dx = screen.X - presentedAt.X - offsetX;
        var dy = screen.Y - presentedAt.Y - offsetY;
        var xAt = facing == 1 ? dx : -dx - 1;
        var scale = Motion.Scale;
        if (xAt < -clip.X * scale - radius || xAt >= (clip.Width - clip.X) * scale + radius ||
            dy < -clip.Y * scale - radius || dy >= (clip.Height - clip.Y) * scale + radius) return false;
        var bitmap = sprites.Get(clip, now);
        bool Hit(int xOffset, int yOffset)
        {
            var x = clip.X + (int)Math.Floor((double)(xAt + xOffset) / scale);
            var y = clip.Y + (int)Math.Floor((double)(dy + yOffset) / scale);
            return (uint)x < (uint)clip.Width && (uint)y < (uint)clip.Height &&
                bitmap.GetPixel(frame * clip.Width + x, y).A >= 128;
        }
        if (Hit(0, 0)) return true;
        if (radius <= 0) return false;
        var diagonal = (int)(radius * .7071);
        return Hit(radius, 0) || Hit(-radius, 0) || Hit(0, radius) || Hit(0, -radius) ||
            Hit(diagonal, diagonal) || Hit(diagonal, -diagonal) || Hit(-diagonal, diagonal) || Hit(-diagonal, -diagonal);
    }

    public bool Speak(string message, double seconds = 3, bool protect = false, int priority = 3, double minimum = 0,
        string? id = null, string? channel = null, bool wrapped = false, bool christmasGreeting = false)
    {
        if (!bubbles || now < speechProtectedUntil || (Speaking && priority < speechPriority)) return false;
        speech = message;
        christmasSpeech = christmasGreeting;
        speechWrapped = wrapped;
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
        christmasSpeech = false;
        speechUntil = speechProtectedUntil = 0;
        CloseBubble();
    }
    public void Heart() => heartUntil = now + 1.5;
    internal void ClearHeart() => heartUntil = 0;
    internal void Note(double time) => noteStarted = time;

    internal void ClearCallNote()
    {
        noteStarted = null;
        callNote?.Hide();
    }

    private Point SpriteLocation() => new((int)Math.Round(Motion.Position.X) - offsetX, (int)Math.Round(Motion.Position.Y) - offsetY);

    public void Render(double time)
    {
        if (!Visible) return;
        now = time;
        AdvancePetFeedback();
        if (noteStarted is { } started)
        {
            if (time - started >= CallNoteWindow.Duration) ClearCallNote();
            else (callNote ??= new(Motion.Scale, TopMost)).Present(Motion, time - started);
        }
        if (speech is not null && speechUntil <= time) speech = pendingSpeechId = speechChannel = null;
        var clip = sprites.Definition(Motion.Species, Motion.SpriteState);
        var frame = Motion.AtRoachCorner ? 0 : clip.Key == "coo" ? CooPhrase.Frame(Motion.Elapsed, Motion.LongCoo) :
            Sprites.Frame(clip, Motion.SpriteElapsed);
        var heart = HeartVisible;
        var hat = (GreetingHat || BirdOutfits.WearsHat(Motion.Profile)) && BirdOutfits.ShowsHat(clip.Key);
        var key = (clip.Key, frame, Motion.Facing, heart, Carried, hat);
        var location = SpriteLocation();
        var dirty = painted != key;
        if (!dirty && presentedAt == location) return;
        if (dirty)
        {
            graphics.Clear(Color.Transparent);
            sprites.Draw(graphics, clip, frame, Motion.Scale, offsetX, offsetY, Motion.Facing, time);
            if (hat)
                sprites.DrawChristmasHat(graphics, Motion.Species, clip, frame, Motion.Scale, offsetX, offsetY, Motion.Facing, time);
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
        }
        surface.Present(Handle, location);
        (presentedAt, painted) = (location, key);
        if (PetMode) UpdatePetCursor(Cursor.Position);
        Presents++;
    }

    public void SaveFrame(string filename) => canvas.Save(filename, ImageFormat.Png);
    internal Point FrameOrigin => presentedAt;

    internal bool PresentSpeech(double time, List<Rectangle> occupied, Rectangle? keepClear = null)
    {
        if (!Visible || speech is null || speechUntil <= time) { CloseBubble(); return false; }
        if (presentedSpeech != speech || presentedWrapped != speechWrapped || bubble is null)
        {
            CloseBubble(); presentedSpeech = speech;
            presentedWrapped = speechWrapped;
            bubble = new(speech, Motion.Dpi, largeSpeech, TopMost, speechWrapped);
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
        if (painted is { Hat: true } pose)
        {
            var clip = sprites.Definition(Motion.Species, pose.Pose);
            var hat = sprites.ChristmasHatBounds(Motion.Species, clip, pose.Frame, Motion.Scale,
                presentedAt.X + offsetX, presentedAt.Y + offsetY, pose.Facing);
            head.Y = Math.Min(head.Y, hat.Top - Motion.Scale);
        }
        if (bubble.Present(head, Motion.Area, occupied, keepClear) is not { } position)
        {
            ClearSpeech();
            return false;
        }
        occupied.Add(position);
        if (pendingSpeechId is { } id)
        {
            pendingSpeechId = null;
            SpeechPresented?.Invoke(this, id);
        }
        return true;
    }

    private void CloseBubble() { bubble?.Dispose(); bubble = null; presentedSpeech = null; }
    internal void SaveSpeechFrame(string filename) => bubble?.SaveFrame(filename);

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            FinishGesture(true);
            graphics.Dispose();
            canvas.Dispose();
            surface.Dispose();
            CloseBubble();
            callNote?.Dispose(); callNote = null;
        }
        base.Dispose(disposing);
    }
}
