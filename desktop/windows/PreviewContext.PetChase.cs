namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string PetRequestSpeech = "pet-request";
    private const double PetChaseGrace = .25, PetChaseDuration = 6;
    private BirdSpriteWindow? petTarget, petChaser;
    private double? petHandAwaySince, petChaseDeadline;
    private bool petRequestSpoken;

    private void AdvancePetChase(Point? hand, double step, bool handPressed = false)
    {
        if (petTarget is not { } follower) return;
        if (!petMode || hidden || measurementMode || hand is not { } pointer || !display.Area.Contains(pointer) ||
            desktopMenu.IsOpen || settingsVisible || birdhouse?.Visible == true || items.Lure is not null ||
            !follower.Visible)
        {
            StopPetChase();
            return;
        }
        if (follower.OnBody(pointer))
        {
            if (petChaseDeadline is not null) StopPetChase();
            else petHandAwaySince = null;
            return;
        }
        follower.CancelPetReply();
        if (focusMode) return;
        petHandAwaySince ??= activeTime;
        if (handPressed || follower.GestureInProgress)
        {
            if (petChaseDeadline is not null) StopPetChase();
            return;
        }
        if (activeTime - petHandAwaySince.Value < PetChaseGrace) return;
        petChaseDeadline ??= activeTime + PetChaseDuration;
        if (activeTime >= petChaseDeadline)
        {
            StopPetChase(keepRequest: true);
            return;
        }
        if (follower.Motion.RoachBottomParked)
        {
            StopPetChase();
            return;
        }
        if (!CanChaseHand(follower))
        {
            if (petChaser is not null) StopPetChase();
            return;
        }
        petChaser = follower;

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
            motion.Follow(target, Math.Clamp(ItemCatalog.Shared.WalkSpeed(motion.Species) * 1.5, 105, 170), step);
        else
        {
            if (Math.Abs(pointer.X - motion.Position.X) > 3 * motion.Dpi) motion.LookToward(pointer.X);
            if (!petRequestSpoken && !follower.Speaking &&
                Speak(motion, "pet_request", channel: PetRequestSpeech))
                petRequestSpoken = true;
        }
    }

    private bool CanChaseHand(BirdSpriteWindow bird)
    {
        var motion = bird.Motion;
        return bird != cooBird && !motion.Airborne && !motion.TrickInProgress && !items.IsBusy(motion) &&
            !bird.InSpeechChannel(ContextGreetings.Channel(ContextGreetings.Kind.Nightmare)) &&
            !bird.InSpeechChannel(GreetingPreviewChannel) &&
            (bird == petChaser && IsChasePose(motion) || motion.State == "pet_happy" ||
                !motion.UserAction && !motion.TaskDriven && activeTime >= motion.BusyUntil &&
                motion.State is "idle" or "blink" or "walk" or "look_around" or "preen" or "stare" or "one_leg_stand");
    }

    private static PointF HandAtBodyHeight(BirdMotion motion, Point pointer) =>
        new(pointer.X, motion.Roaming == "bottom" ? motion.Position.Y : pointer.Y + 22 * motion.Scale);

    private static bool IsChasePose(BirdMotion motion) => motion.TaskDriven && motion.State is "run" or "walk" or "look_around";

    private void StopPetChase(BirdSpriteWindow? bird = null, bool keepRequest = false)
    {
        if (petTarget is not { } follower || (bird is not null && bird != follower)) return;
        if (petChaser == follower && IsChasePose(follower.Motion)) follower.Motion.Start("idle");
        follower.CancelPetReply();
        if (!keepRequest && follower.InSpeechChannel(PetRequestSpeech)) follower.ClearSpeech();
        petTarget = null;
        petChaser = null;
        petHandAwaySince = petChaseDeadline = null;
        petRequestSpoken = false;
    }
}
