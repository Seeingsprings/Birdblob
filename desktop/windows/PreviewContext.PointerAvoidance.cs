namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string AvoidPointerKey = "avoidPointer";
    private const string AvoidCaretKey = "avoidCaret";
    private const string CaretSpeech = "caret-yield";
    private const double PointerDwell = .5, PointerCooldown = 2;
    private const double CaretSpeechInterval = 30;
    private readonly DesktopCaret caretProbe = new();
    private bool avoidanceWasEnabled;
    private CaretIdentity? previousCaret;
    private CaretIdentity? caretSpeechIdentity;
    private double nextCaretSpeechAt;
    private static readonly (float X, float Y)[] AvoidanceDirections =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (.7071f, .7071f), (.7071f, -.7071f), (-.7071f, .7071f), (-.7071f, -.7071f)
    ];

    private bool DesktopAvoidanceAllowed =>
        !measurementMode && !hidden && !petMode && !focusMode && !desktopMenu.IsOpen && !settingsVisible &&
        birdhouse?.Visible != true && items.Lure is null;

    private bool PointerAvoidanceEnabled => DesktopAvoidanceAllowed && SaveFile.Read(Settings, AvoidPointerKey, false);
    private bool CaretAvoidanceEnabled => DesktopAvoidanceAllowed && SaveFile.Read(Settings, AvoidCaretKey, false);

    private void AdvancePointerAvoidance(Point? pointer, CaretSample? caret = null)
    {
        var caretChanged = previousCaret != caret?.Identity;
        previousCaret = caret?.Identity;
        foreach (var bird in birds)
        {
            var motion = bird.Motion;
            if (bird.CaretRetreat != caret?.Identity) bird.CaretRetreat = null;
            if ((pointer is not { } p || !motion.Area.Contains(p)) && (caret is not { } c || !motion.Area.IntersectsWith(c.Bounds)) ||
                !bird.Visible || bird.GestureInProgress ||
                motion.UserAction || motion.TaskDriven || motion.Airborne || motion.TrickInProgress || items.IsBusy(motion))
            {
                motion.CancelPointerAvoidance();
                bird.CaretRetreat = null;
                continue;
            }
            if (motion.State == BirdMotion.PointerAvoidanceState) continue;
            if (activeTime < motion.PointerAvoidanceReadyAt || !CanSpeakOnDesktop(bird))
            {
                motion.PointerNearbyFor = motion.CaretNearbyFor = 0;
                continue;
            }
            var margin = (int)Math.Ceiling(18 * motion.Dpi);
            var pointerNear = pointer is { } pt && motion.Area.Contains(pt) && bird.NearBody(pt, margin);
            var caretNear = caret is { } sample && motion.Area.IntersectsWith(sample.Bounds) &&
                CaretNearBody(bird, Rectangle.Intersect(motion.Area, sample.Bounds), margin);
            motion.PointerNearbyFor = pointerNear ? motion.PointerNearbyFor + FrameStep : 0;
            motion.CaretNearbyFor = caretNear ? (caretChanged ? 0 : motion.CaretNearbyFor) + FrameStep : 0;
            if ((caretNear ? motion.CaretNearbyFor : motion.PointerNearbyFor) + 1e-9 < PointerDwell) continue;
            var target = caretNear ? CaretAvoidanceTarget(motion, caret!.Value.Bounds, bird.BodyWidth) :
                PointerAvoidanceTarget(motion, pointer!.Value);
            motion.PointerNearbyFor = motion.CaretNearbyFor = 0;
            motion.PointerAvoidanceReadyAt = activeTime + PointerCooldown;
            if (target is { } goal)
            {
                bird.CaretRetreat = caretNear ? caret!.Value.Identity : null;
                motion.StepAwayFromPointer(goal, caret: caretNear);
            }
        }
    }

    private void CompleteCaretRetreat(BirdSpriteWindow bird, string previousState, CaretSample? caret)
    {
        if (bird.CaretRetreat is not { } identity || bird.Motion.State == BirdMotion.PointerAvoidanceState) return;
        bird.CaretRetreat = null;
        if (previousState != BirdMotion.PointerAvoidanceState || bird.Motion.State != "idle" ||
            caret is not { } sample || identity != sample.Identity || !CaretAvoidanceEnabled ||
            !SaveFile.Read(Settings, "bubbles", true) || activeTime < nextCaretSpeechAt ||
            !CanSpeakOnDesktop(bird) || birds.Any(other => other.InSpeechChannel(CaretSpeech)) ||
            CaretClearance(bird.Motion, bird.Motion.Position, sample.Bounds) < bird.BodyWidth) return;

        var line = random.Next(3) switch
        {
            0 => T("我是不是挡住你了？", "Was I in your way?"),
            1 => T("好鸟不挡路！", "Good birds make room!"),
            _ => T("借过一下，我挪挪。", "I'll scoot over.")
        };
        if (bird.Speak(line, 2.5, priority: 1, channel: CaretSpeech)) caretSpeechIdentity = identity;
    }

    private void PresentDesktopSpeech(BirdSpriteWindow bird, double now, CaretSample? caret)
    {
        if (!bird.InSpeechChannel(CaretSpeech)) { bird.PresentSpeech(now, occupiedSpeech); return; }
        if (caret is not { } sample || sample.Identity != caretSpeechIdentity || !CaretAvoidanceEnabled ||
            !SaveFile.Read(Settings, "bubbles", true))
        {
            bird.ClearSpeech();
            return;
        }
        var guard = Rectangle.Inflate(sample.Bounds, Math.Max(bird.BodyWidth, (int)Math.Ceiling(50 * bird.Motion.Dpi)),
            Math.Max(sample.Bounds.Height, (int)Math.Ceiling(14 * bird.Motion.Dpi)));
        if (bird.PresentSpeech(now, occupiedSpeech, guard) && activeTime >= nextCaretSpeechAt)
            nextCaretSpeechAt = activeTime + CaretSpeechInterval;
    }

    private static bool CaretNearBody(BirdSpriteWindow bird, Rectangle caret, int margin)
    {
        var x = caret.Left + caret.Width / 2;
        var bottom = caret.Bottom - 1;
        var nearestY = (int)Math.Clamp(bird.Motion.Position.Y - 24 * bird.Motion.Scale, caret.Top, bottom);
        return bird.NearBody(new(x, nearestY), margin) || bird.NearBody(new(x, caret.Top), margin) ||
            bird.NearBody(new(x, bottom), margin);
    }

    internal static PointF? PointerAvoidanceTarget(BirdMotion motion, PointF pointer)
    {
        var perch = motion.Position;
        if (!motion.Reachable(perch) || motion.Fit(perch) != perch) return null;
        float Clearance(PointF at) => BirdMotion.Distance(new(at.X, at.Y - 24 * motion.Scale), pointer);
        var bestClearance = Clearance(perch) + 18 * motion.Dpi;
        var step = 85 * motion.Dpi;
        PointF? best = null;
        foreach (var (x, y) in AvoidanceDirections)
        {
            if (motion.Roaming == "bottom" && y != 0) continue;
            var candidate = motion.FitRoaming(new(perch.X + step * x, perch.Y + step * y));
            var clearance = Clearance(candidate);
            if (clearance <= bestClearance) continue;
            best = candidate;
            bestClearance = clearance;
        }
        return best;
    }

    private static float CaretClearance(BirdMotion motion, PointF feet, Rectangle caret)
    {
        var center = new PointF(feet.X, feet.Y - 24 * motion.Scale);
        return BirdMotion.Distance(center, new(Math.Clamp(center.X, caret.Left, caret.Right),
            Math.Clamp(center.Y, caret.Top, caret.Bottom)));
    }

    private static PointF? CaretAvoidanceTarget(BirdMotion motion, Rectangle caret, int bodyWidth)
    {
        var perch = motion.Position;
        if (!motion.Reachable(perch) || motion.Fit(perch) != perch) return null;
        var initial = CaretClearance(motion, perch, caret);
        var desired = 2.5f * bodyWidth; // Two body widths of open space beyond the bird's approximate edge.
        var reach = desired + initial;
        var bestClearance = initial + 18 * motion.Dpi;
        var shortest = float.MaxValue;
        PointF? best = null;
        foreach (var (x, y) in AvoidanceDirections)
        {
            if (motion.Roaming == "bottom" && y != 0) continue;
            for (var i = 1; i <= 16; i++)
            {
                var step = reach * i / 16;
                var candidate = motion.FitRoaming(new(perch.X + x * step, perch.Y + y * step));
                var clearance = CaretClearance(motion, candidate, caret);
                if (clearance <= initial + 18 * motion.Dpi) continue;
                if (clearance >= desired)
                {
                    var distance = BirdMotion.Distance(perch, candidate);
                    if (distance < shortest) { shortest = distance; best = candidate; }
                }
                else if (shortest == float.MaxValue && clearance > bestClearance)
                {
                    best = candidate;
                    bestClearance = clearance;
                }
            }
        }
        return best;
    }
}
