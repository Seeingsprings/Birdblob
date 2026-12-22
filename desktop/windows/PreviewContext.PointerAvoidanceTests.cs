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

            context.Settings[AvoidPointerKey] = false;
            check(!context.CaretAvoidanceEnabled, "Text cursor avoidance starts off for an existing save.");
            context.Settings[AvoidCaretKey] = true;
            check(context.CaretAvoidanceEnabled && !context.PointerAvoidanceEnabled, "Text avoidance can run without mouse avoidance.");
            motion.ChangeRoaming("bottom");
            Place(bird, motion.FitRoaming(new(area.Left + area.Width / 2, area.Bottom)));
            var anchorBeforeCaret = motion.Home;
            motion.PointerAvoidanceReadyAt = 0;
            bird.Render(now);
            var text = Torso();
            var textbox = new CaretSample(new(text.X + 4, text.Y - 10, 1, 20), new(1, 2, 0, "textbox"));
            var differentControl = textbox with { Identity = textbox.Identity with { RuntimeId = "other" } };
            var otherDisplay = textbox with { Bounds = new(area.Right + 2, text.Y - 10, 1, 20) };
            var opposedPointer = new Point(text.X - 4, text.Y);
            check(bird.NearBody(opposedPointer, 18) && CaretNearBody(bird, textbox.Bounds, 18),
                "Both hazards are near the bird, on opposite sides.");
            AdvanceCaret(textbox, 14);
            AdvanceCaret(otherDisplay, 15);
            check(motion.State == "idle", "A brief text cursor pass or an insertion point on another monitor does not move the bird.");
            AdvanceCaret(textbox, 14);
            AdvanceCaret(null, 1);
            AdvanceCaret(textbox, 14);
            AdvanceCaret(differentControl, 14);
            check(motion.State == "idle", "Loss and a change of focused controls reset the caret dwell independently.");
            motion.PointerNearbyFor = 14 * FrameStep;
            AdvanceCaret(differentControl, 1, opposedPointer);
            check(motion.State == BirdMotion.PointerAvoidanceState, "An eligible active text cursor triggers the existing quiet walk.");
            var original = motion.Position;
            motion.Tick(FrameStep, autonomous: false);
            check(motion.Position.X < original.X && motion.Home == anchorBeforeCaret && !bird.Speaking,
                "With both hazards present, the bird walks away from the caret rather than the mouse.");
            AdvanceCaret(textbox, 15, opposedPointer);
            check(motion.State == BirdMotion.PointerAvoidanceState, "The second hazard cannot start a separate walk.");
            FinishRetreat(bird, textbox);
            check(!bird.Speaking, "A change of focused editor during the walk cancels the pending joke.");

            motion.ChangeRoaming("desktop");
            Place(bird, motion.Fit(new(area.Left + area.Width / 2, area.Top + area.Height * .58f)));
            motion.PointerAvoidanceReadyAt = 0;
            bird.Render(now);
            text = Torso();
            textbox = textbox with { Bounds = new(text.X + 3, text.Y - 10, 1, 20) };
            context.Settings["bubbles"] = true;
            AdvanceCaret(textbox, 16);
            check(motion.State == BirdMotion.PointerAvoidanceState && !bird.Speaking, "No joke is spoken while the bird is making room.");
            FinishRetreat(bird, textbox);
            var clearance = CaretClearance(motion, motion.Position, textbox.Bounds);
            check(clearance >= 2.5f * bird.BodyWidth && clearance < 2.75f * bird.BodyWidth && motion.Reachable(motion.Position),
                "A clear desktop supports a gap of about two visible body widths beyond the bird.");
            check(bird.InSpeechChannel(CaretSpeech), "A completed caret retreat offers a short joke.");
            var offered = ItemCatalog.Shared.BubbleEntries(motion.Species).SingleOrDefault(entry =>
                entry.Hint == "caret_yield" && ItemCatalog.Localize(context.Language, entry.Text) == bird.CurrentSpeech);
            check(offered is not null && !context.bubbleProgress.Heard(offered.Id),
                "A species-specific caret line is in the catalog but not collected before display.");
            context.occupiedSpeech.Clear();
            context.PresentDesktopSpeech(bird, now, textbox);
            var guard = Rectangle.Inflate(textbox.Bounds, Math.Max(bird.BodyWidth, (int)Math.Ceiling(50 * motion.Dpi)),
                Math.Max(textbox.Bounds.Height, (int)Math.Ceiling(14 * motion.Dpi)));
            check(context.occupiedSpeech.Count == 1 && !context.occupiedSpeech[0].IntersectsWith(guard) &&
                context.nextCaretSpeechAt == context.activeTime + CaretSpeechInterval &&
                offered is not null && context.bubbleProgress.Heard(offered.Id),
                "Only a safely placed visible line is collected and starts the flock's cooldown.");
            context.PresentDesktopSpeech(bird, now, differentControl);
            check(!bird.Speaking, "A live joke closes when the focused editor changes.");

            other.Motion.ChangeRoaming("desktop");
            Place(other, motion.Position);
            other.CaretRetreat = textbox.Identity;
            other.Motion.StepAwayFromPointer(motion.Position, caret: true);
            FinishRetreat(other, textbox);
            check(!other.Speaking, "A second bird cannot add a joke during the first bird's cooldown.");
            context.activeTime += CaretSpeechInterval;
            context.Settings["bubbles"] = false;
            other.CaretRetreat = textbox.Identity;
            other.Motion.StepAwayFromPointer(motion.Position, caret: true);
            FinishRetreat(other, textbox);
            check(!other.Speaking, "Showing bubbles is optional, even after the cooldown.");

            var around = new Rectangle(0, 0, 500, 300);
            var head = new Point(250, 150);
            var size = new Size(140, 40);
            var blocked = new Rectangle(175, 92, 150, 56);
            check(SpeechBubble.FindPosition(head, around, size, [], blocked) is { } safe && !safe.IntersectsWith(blocked) &&
                SpeechBubble.FindPosition(head, around, size, [], around) is null,
                "Bubble placement tries a nearby alternative and skips a fully blocked area.");

            var tight = new BirdMotion(new() { ["roaming"] = "bottom" },
                new("scaled-left", new(-600, -120, 90, 500), 1.5f), 3, new(.5f, .5f), new(1));
            check(CaretAvoidanceTarget(tight, new(-556, 220, 1, 35), 150) is null,
                "An occupied bottom-only perch with no safe sideways step stays put on a scaled secondary monitor.");
            var edge = new BirdMotion(new() { ["roaming"] = "nearby" },
                new("scaled-left", new(-1500, -300, 1300, 900), 1.5f), 4, new(.07f, .6f), new(1));
            var nearEdge = new Rectangle((int)edge.Position.X + 5, (int)edge.Position.Y - 24 * edge.Scale, 1, 30);
            check(CaretAvoidanceTarget(edge, nearEdge, 52 * edge.Scale) is { } fallback &&
                edge.Area.Contains(Point.Round(fallback)) && edge.Reachable(fallback) &&
                CaretClearance(edge, fallback, nearEdge) > 200 &&
                CaretClearance(edge, fallback, nearEdge) < 2.5f * 52 * edge.Scale,
                "A large bird on a scaled secondary monitor takes the best available gap inside its roaming radius.");
            check(DesktopCaret.Bounds(-300.5, -42, 0, 27) == new Rectangle(-301, -42, 2, 27) &&
                DesktopCaret.Bounds(0, 0, 40, 0) is null && DesktopCaret.Bounds(double.NaN, 0, 1, 15) is null &&
                DesktopCaret.Bounds(int.MaxValue, 0, 1, 15) is null,
                "Physical caret geometry preserves negative monitor coordinates and rejects malformed bounds.");
            check(DesktopCaret.Fresh(100, 400) && !DesktopCaret.Fresh(100, 401) && !DesktopCaret.Fresh(100, 99),
                "A background sample expires even while its provider is still busy.");
            check(CaretAutomation.AdjacentEdge(new(9, 5, 5, 20), new(14, 5, 8, 20)) == new Rectangle(14, 5, 1, 20) &&
                CaretAutomation.AdjacentEdge(new(14, 5, 8, 20), new(9, 5, 5, 20)) == new Rectangle(14, 5, 1, 20) &&
                CaretAutomation.AdjacentEdge(new(9, 5, 5, 20), new(14, 25, 8, 20)) is null,
                "Adjacent geometry works in both text directions and does not guess between visual lines.");

            void Advance(Point p, int steps)
            {
                for (var i = 0; i < steps; i++)
                {
                    context.activeTime += FrameStep;
                    context.AdvancePointerAvoidance(context.PointerAvoidanceEnabled ? p : null);
                }
            }

            void AdvanceCaret(CaretSample? sample, int steps, Point? mouse = null)
            {
                for (var i = 0; i < steps; i++)
                {
                    context.activeTime += FrameStep;
                    context.AdvancePointerAvoidance(mouse, context.CaretAvoidanceEnabled ? sample : null);
                }
            }

            void FinishRetreat(BirdSpriteWindow subject, CaretSample sample)
            {
                for (var i = 0; subject.Motion.State == BirdMotion.PointerAvoidanceState && i < 90; i++)
                {
                    context.activeTime += FrameStep;
                    context.TickMotion(subject, sample);
                }
                subject.Render(now);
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
