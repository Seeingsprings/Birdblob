namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestPointerAvoidance(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "pointer-avoidance");
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        storage.Write(SaveFile.Defaults());
        using var context = new PreviewContext(storage, suite, []);
        try
        {
            context.timer.Stop();
            var bird = context.birds[0];
            var motion = bird.Motion;
            var area = motion.Area;
            var now = context.clock.Elapsed.TotalSeconds;
            motion.ChangeRoaming("bottom");
            Place(bird, motion.FitRoaming(new(area.Left + area.Width / 2, area.Bottom)));
            var start = motion.Position;
            var anchor = motion.Home;
            var other = context.birds[1];
            Place(other, new(area.Left + area.Width * .25f, area.Top + area.Height * .55f));
            other.Render(now);
            var otherStart = other.Motion.Position;
            bird.Render(now);
            var pointer = Torso();
            check(bird.OnBody(pointer) && !context.PointerAvoidanceEnabled &&
                !other.NearBody(pointer, (int)(18 * motion.Dpi)), "Avoidance starts off and uses a visible bird silhouette.");
            context.Settings[AvoidPointerKey] = true;
            Advance(pointer, 14);
            check(motion.Position == start && motion.State == "idle", "Passing the bird or hovering just under half a second does not move it.");
            Advance(new Point(area.Right + 1, pointer.Y), 1);
            Advance(pointer, 14);
            check(motion.State == "idle", "Crossing the work area resets the hover timer.");
            Advance(pointer, 1);
            check(motion.State == BirdMotion.PointerAvoidanceState && motion.SpriteState == "walk" && motion.Position == start,
                "Half a second starts a quiet step without teleporting.");
            motion.Tick(FrameStep, autonomous: false);
            check(motion.Position != start && BirdMotion.Distance(start, motion.Position) < 10 * motion.Dpi,
                "The first frame moves a small distance.");
            for (var i = 0; i < 24; i++) motion.Tick(FrameStep, autonomous: false);
            bird.Render(now);
            check(motion.Position.Y == start.Y && motion.Reachable(motion.Position) && motion.Home == anchor &&
                motion.Position != start && !bird.Speaking && other.Motion.Position == otherStart,
                "The bottom bird only steps sideways, preserves its anchor, and leaves the other bird alone.");
            Advance(Torso(), 15);
            check(motion.State == "idle", "The bird will not step again during its cooldown.");
            context.activeTime += PointerCooldown;
            context.SetPetMode(true);
            Advance(Torso(), 20);
            check(motion.State == "idle" && !context.PointerAvoidanceEnabled, "Scritches suspends avoidance.");
            context.SetPetMode(false);
            context.settingsVisible = true;
            Advance(Torso(), 20);
            check(motion.State == "idle", "An open settings panel suspends avoidance.");
            context.settingsVisible = false;
            motion.TaskPose("eat", 4);
            Advance(Torso(), 20);
            check(motion.State == "eat", "Eating is not interrupted.");

            motion.ChangeRoaming("nearby");
            Place(bird, motion.Home);
            var nearby = PointerAvoidanceTarget(motion, new PointF(motion.Position.X + 30, motion.Position.Y - 30));
            check(nearby is { } target && motion.Reachable(target) && motion.Home == motion.Position,
                "Nearby mode finds some clearance within the unchanged anchor radius.");

            void Advance(Point p, int steps)
            {
                for (var i = 0; i < steps; i++)
                {
                    context.activeTime += FrameStep;
                    context.AdvancePointerAvoidance(context.PointerAvoidanceEnabled ? p : null);
                }
            }

            Point Torso()
            {
                var at = Point.Round(motion.Position);
                for (var dy = -20; dy >= -36; dy--)
                    if (bird.OnBody(new(at.X, at.Y + dy * motion.Scale))) return new(at.X, at.Y + dy * motion.Scale);
                throw new InvalidOperationException("The crow has no visible torso near its usual perch.");
            }
        }
        finally { context.ExitThread(); }
    }
}
