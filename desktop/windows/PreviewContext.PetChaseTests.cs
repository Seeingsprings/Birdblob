namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private static void TestPetChase(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "pet-chase");
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var save = SaveFile.Defaults();
        save["settings"]!["muted"] = true;
        save["settings"]!["scale"] = 2;
        storage.Write(save);
        using var context = new PreviewContext(storage, suite, []);
        try
        {
            context.timer.Stop();
            var crow = context.birds[0];
            var heron = context.birds[1];
            var area = context.display.Area;
            var y = area.Top + .8f * area.Height;
            var time = context.clock.Elapsed.TotalSeconds;
            Place(crow, new(area.Left + .23f * area.Width, y));
            Place(heron, new(area.Left + .59f * area.Width, y));
            heron.Motion.ChangeRoaming("nearby");
            heron.Motion.Start("idle");
            crow.Render(time);
            heron.Render(time);
            var perch = heron.Motion.Position;
            var scale = heron.Motion.Scale;
            var hand = new Point(Math.Min(area.Right - 1, (int)perch.X + 55 * scale), (int)perch.Y - 22 * scale);
            var asked = 0;
            heron.SpeechPresented += (_, id) => { if (id == "heron/pet_request/1") asked++; };

            context.AdvancePetChase(hand, FrameStep);
            check(!heron.Motion.TaskDriven && !crow.Motion.TaskDriven, "The pointer is ignored before Scritches mode is enabled.");
            context.SetPetMode(true);
            Step(hand, .2);
            check(heron.Motion is { State: "walk", TaskDriven: true } && heron.Motion.Position.X > perch.X &&
                !crow.Motion.TaskDriven && !heron.Speaking && !heron.GestureInProgress,
                "Only the closest available bird approaches; it does not click or speak while still walking.");
            Step(hand, 1.6);
            check(heron.Motion.State == "look_around" && heron.Motion.Reachable(heron.Motion.Position) && heron.Motion.Home == perch &&
                !heron.OnBody(hand) && !heron.HeartVisible && asked == 1 && heron.CurrentSpeech?.Contains("摸摸我的脑袋") == true,
                "The heron stops short of the pointer and asks to be petted, within its roaming range.");
            var position = heron.Motion.Position;
            Step(hand, 11);
            check(asked == 1 && heron.Motion.Position == position, "A still hand does not cause repeated pleas or motion.");

            var torso = new Point((int)position.X, (int)position.Y - 20 * scale);
            check(heron.OnBody(torso), "The palm can touch the torso after the heron arrives.");
            context.AdvancePetChase(torso, FrameStep);
            check(!heron.Motion.TaskDriven && heron.Motion.Position == position, "Hovering the body stops pursuit.");

            var leftHand = new Point(Math.Max(area.Left, (int)perch.X - 37 * scale), (int)perch.Y - 22 * scale);
            crow.Motion.Start("sleep");
            Step(leftHand, .2);
            check(heron.Motion.TaskDriven && heron.Motion.Position.X < position.X, "Moving the pointer redirects the chase.");
            context.AdvancePetChase(new Point(area.Right + 1, hand.Y), FrameStep);
            check(!heron.Motion.TaskDriven, "A pointer on another display releases the pursuing bird.");

            // A distant cursor still cannot pull a bottom-only bird up the desktop.
            heron.Motion.ChangeRoaming("bottom");
            for (var i = 0; i < 120 && heron.Motion.Airborne; i++) heron.Motion.Tick(FrameStep, autonomous: false);
            heron.Motion.Start("idle");
            var beforeBottomChase = heron.Motion.Position;
            var above = new Point(area.Right - 1, area.Top + 5);
            Step(above, 1.6);
            check(heron.Motion.Position.Y == beforeBottomChase.Y && heron.Motion.Position.X > beforeBottomChase.X &&
                heron.Motion.TaskDriven, "Bottom-only birds follow horizontally.");
            context.SetPetMode(false);
            check(!heron.Motion.TaskDriven && !heron.InSpeechChannel(PetRequestSpeech) && !heron.PetMode,
                "Ending Scritches mode releases the bird and dismisses the request.");

            heron.Motion.Start(BirdTricks.Roach, user: true);
            for (var i = 0; i < 200 && heron.Motion.TrickInProgress; i++) context.TickMotion(heron);
            var corner = heron.Motion.Position;
            context.RebuildWindows();
            heron = context.birds[1];
            context.birds[0].Motion.Start("sleep");
            context.SetPetMode(true);
            var farHand = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
            Step(farHand, 1.6);
            check(heron.Motion.RoachBottomParked && !heron.Motion.TaskDriven && heron.Motion.Position == corner &&
                !heron.InSpeechChannel(PetRequestSpeech),
                "Redrawing the birds and enabling Scritches does not pull a bottom-mode heron away from its corner.");

            void Step(Point pointer, double seconds)
            {
                for (var i = 0; i < (int)Math.Round(seconds / FrameStep); i++)
                {
                    context.activeTime += FrameStep;
                    context.TickMotion(heron);
                    context.AdvancePetChase(pointer, FrameStep);
                    heron.Render(time += FrameStep);
                    heron.PresentSpeech(time, []);
                }
            }
        }
        finally { context.ExitThread(); }
    }
}
