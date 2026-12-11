namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string AvoidPointerKey = "avoidPointer";
    private const double PointerDwell = .5, PointerCooldown = 2;
    private bool pointerAvoidanceWasEnabled;
    private static readonly (float X, float Y)[] AvoidanceDirections =
    [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (.7071f, .7071f), (.7071f, -.7071f), (-.7071f, .7071f), (-.7071f, -.7071f)
    ];

    private bool PointerAvoidanceEnabled =>
        !measurementMode && !hidden && !petMode && !focusMode && !desktopMenu.IsOpen && !settingsVisible &&
        birdhouse?.Visible != true && items.Lure is null && SaveFile.Read(Settings, AvoidPointerKey, false);

    private void AdvancePointerAvoidance(Point? pointer)
    {
        foreach (var bird in birds)
        {
            var motion = bird.Motion;
            if (pointer is not { } p || !motion.Area.Contains(p) || !bird.Visible || bird.GestureInProgress ||
                motion.UserAction || motion.TaskDriven || motion.Airborne || motion.TrickInProgress || items.IsBusy(motion))
            {
                motion.CancelPointerAvoidance();
                continue;
            }
            if (motion.State == BirdMotion.PointerAvoidanceState) continue;
            if (activeTime < motion.PointerAvoidanceReadyAt || !CanSpeakOnDesktop(bird) ||
                !bird.NearBody(p, (int)Math.Ceiling(18 * motion.Dpi)))
            {
                motion.PointerNearbyFor = 0;
                continue;
            }
            motion.PointerNearbyFor += FrameStep;
            if (motion.PointerNearbyFor + 1e-9 < PointerDwell) continue;
            motion.PointerNearbyFor = 0;
            motion.PointerAvoidanceReadyAt = activeTime + PointerCooldown;
            if (PointerAvoidanceTarget(motion, p) is { } target) motion.StepAwayFromPointer(target);
        }
    }

    internal static PointF? PointerAvoidanceTarget(BirdMotion motion, PointF pointer)
    {
        var perch = motion.Position;
        if (!motion.Reachable(perch) || motion.Fit(perch) != perch) return null;
        // Measure clearance from the bird's middle rather than its feet.
        var centerY = 24 * motion.Scale;
        float Clearance(PointF at) => BirdMotion.Distance(new(at.X, at.Y - centerY), pointer);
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
}
