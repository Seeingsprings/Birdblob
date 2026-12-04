namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string PetRequestSpeech = "pet-request";
    private BirdSpriteWindow? petChaser;
    private bool petRequestPending;
    private double nextPetRequestAt;

    private void AdvancePetChase(Point? hand, double step)
    {
        if (!petMode || hidden || measurementMode || hand is not { } pointer || !display.Area.Contains(pointer) ||
            desktopMenu.IsOpen || settingsVisible || birdhouse?.Visible == true || items.Lure is not null ||
            weatherSpeaker is not null || birds.Any(b => b.GestureInProgress || b.OnBody(pointer)))
        {
            StopPetChase();
            return;
        }

        var follower = birds.Where(CanChaseHand).MinBy(b => BirdMotion.Distance(b.Motion.Position, HandAtBodyHeight(b.Motion, pointer)));
        if (follower != petChaser)
        {
            StopPetChase();
            petChaser = follower;
            petRequestPending = true;
        }
        if (follower is null) return;

        var motion = follower.Motion;
        var handAtFeet = HandAtBodyHeight(motion, pointer);
        var distance = BirdMotion.Distance(motion.Position, handAtFeet);
        var gap = 29 * motion.Scale;
        // Leave space for the user to move the hand onto the bird.
        var target = distance <= gap ? motion.Position : motion.FitRoaming(new(
            handAtFeet.X + (motion.Position.X - handAtFeet.X) * gap / distance,
            handAtFeet.Y + (motion.Position.Y - handAtFeet.Y) * gap / distance));
        var remaining = BirdMotion.Distance(motion.Position, target);
        var moving = remaining > 3 * motion.Dpi;
        var pose = !moving ? "look_around" : motion.Species is "crow" or "gull" ? "run" : "walk";
        if (!motion.TaskDriven || motion.State != pose) motion.TaskPose(pose, double.PositiveInfinity);

        if (moving)
        {
            if (remaining > 18 * motion.Dpi) petRequestPending = true;
            motion.Follow(target, Math.Clamp(ItemCatalog.Shared.WalkSpeed(motion.Species) * 1.5, 105, 170), step);
        }
        else
        {
            if (Math.Abs(pointer.X - motion.Position.X) > 3 * motion.Dpi) motion.LookToward(pointer.X);
            if (petRequestPending && activeTime >= nextPetRequestAt && !follower.Speaking &&
                Speak(motion, "pet_request", channel: PetRequestSpeech))
            {
                petRequestPending = false;
                nextPetRequestAt = activeTime + 10;
            }
        }
    }

    private bool CanChaseHand(BirdSpriteWindow bird)
    {
        var motion = bird.Motion;
        return bird.Visible && bird != cooBird && !motion.RoachBottomParked && !motion.UserAction && !motion.Airborne && !motion.TrickInProgress &&
            activeTime >= motion.BusyUntil && !items.IsBusy(motion) &&
            !bird.InSpeechChannel(ContextGreetings.Channel(ContextGreetings.Kind.Nightmare)) &&
            !bird.InSpeechChannel(GreetingPreviewChannel) &&
            (bird == petChaser && IsChasePose(motion) ||
                !motion.TaskDriven && motion.State is "idle" or "blink" or "walk" or "look_around" or "preen" or "stare" or "one_leg_stand");
    }

    private static PointF HandAtBodyHeight(BirdMotion motion, Point pointer) =>
        new(pointer.X, motion.Roaming == "bottom" ? motion.Position.Y : pointer.Y + 22 * motion.Scale);

    private static bool IsChasePose(BirdMotion motion) => motion.TaskDriven && motion.State is "run" or "walk" or "look_around";

    private void StopPetChase(BirdSpriteWindow? bird = null)
    {
        if (petChaser is not { } follower || (bird is not null && bird != follower)) return;
        petChaser = null;
        if (IsChasePose(follower.Motion)) follower.Motion.Start("idle");
    }
}
