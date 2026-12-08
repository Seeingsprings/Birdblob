using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestCompanionPolish(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "companion-polish");
        Directory.CreateDirectory(suite);
        var store = new SaveFile(Path.Combine(suite, "profile"));
        using var context = new PreviewContext(store, suite, []);
        try
        {
            context.timer.Stop();
            var crow = context.birds[0];
            var heron = context.birds[1];
            context.Settings["muted"] = true;
            context.activeTime = 30;
            context.AdvanceTips(true);
            check(!context.birds.Any(b => b.InSpeechChannel(IntroTip)), "The intro tip waits for first greetings.");
            foreach (var bird in context.birds) bird.Motion.Profile.Remove("welcomePending");
            context.Settings["bubbles"] = false;
            context.AdvanceTips(true);
            check(!crow.Speaking && SaveFile.Read(context.data, "introTipPending", false), "Disabled bubbles do not consume the intro tip.");
            context.Settings["bubbles"] = true;
            crow.Speak("Another interaction.");
            context.AdvanceTips(true);
            check(crow.CurrentSpeech == "Another interaction." && !heron.Speaking, "Tips do not interrupt existing speech.");
            crow.ClearSpeech();
            context.AdvanceTips(true);
            check(crow.InSpeechChannel(IntroTip) && SaveFile.Read(context.data, "introTipPending", false), "A queued tip is not marked seen.");
            crow.ClearSpeech();
            context.AdvanceTips(true);
            crow.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            check(!SaveFile.Read(store.Load(), "introTipPending", false) && context.bubbleProgress.Count("crow") == 0,
                "Only the displayed tip is saved and no guide line is unlocked.");
            crow.ClearSpeech();
            context.SetPetMode(true);
            context.AdvanceTips(true);
            var tipSpeaker = context.birds.Single(b => b.InSpeechChannel(PetTip));
            tipSpeaker.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            check(SaveFile.Read(store.Load(), "petTipSeen", false), "The first shown scritches tip is saved.");
            context.SetPetMode(false);

            var display = context.display;
            var perch = new PointF(display.Area.Left + .55f * display.Area.Width, display.Area.Top + .65f * display.Area.Height);
            Place(crow, perch);
            crow.Motion.ChangeRoaming("desktop");
            for (var i = 0; i < 60 && crow.Motion.Airborne; i++) crow.Motion.Tick(FrameStep, false);
            crow.Motion.Start("idle");
            context.SaveCheckpoint();
            var saved = store.Load()["profiles"]![0]!.DeepClone();
            context.TrayMenu().Single(c => c.Text == "专注模式").Run!();
            check(context.focusMode && context.birds.All(b => b.Motion is { Focused: true, Roaming: "bottom" }) &&
                context.TrayMenu().Single(c => c.Text == "专注模式").Checked,
                "The tray command switches every resident to a temporary bottom perch.");
            var stationary = crow.Motion.Position;
            for (var i = 0; i < 900; i++) crow.Motion.Tick(FrameStep);
            check(crow.Motion.Position == stationary && crow.Motion.State is "blink" or "preen" or "idle",
                "Focused idle animation never moves the bird.");
            context.SetPetMode(true);
            context.PetInMode(crow, PetFeedback.Start);
            context.AdvancePetChase(new Point(display.Area.Left + 5, display.Area.Top + 5), 1);
            check(!crow.Motion.TaskDriven && crow.HeartVisible, "Focus allows manual scritches but prevents pursuit.");
            context.SetPetMode(false);
            context.CallBird(crow);
            check(crow.Motion.State == "call", "Focus still permits manual calls.");
            context.DropNear(crow, "berry");
            check(context.items.Drops.Any(d => !d.Ambient), "Focus still permits manual food.");
            crow.Motion.Drag(perch);
            crow.Motion.Release();
            for (var i = 0; i < 120; i++) crow.Motion.Tick(FrameStep);
            check(crow.Motion.Reachable(crow.Motion.Position), "Dragging in focus ends at the temporary bottom perch.");
            context.SaveCheckpoint();
            var during = store.Load()["profiles"]![0]!;
            check(JsonNode.DeepEquals(during["perch"], saved["perch"]) && JsonNode.DeepEquals(during["anchor"], saved["anchor"]) &&
                JsonNode.DeepEquals(during["roaming"], saved["roaming"]), "Temporary focus positions and roaming never overwrite the save.");
            context.RebuildWindows(display);
            crow = context.birds[0];
            check(crow.Motion.Focused && crow.Motion.Reachable(crow.Motion.Position), "A display rebuild keeps focus at the bottom.");
            context.SetFocusMode(false);
            check(!crow.Motion.Focused && crow.Motion.Roaming == "desktop" && BirdMotion.Distance(crow.Motion.Position, perch) < 3,
                "Ending focus restores the normal roaming setting and perch.");
            check(!store.Load().ContainsKey("focusMode"), "Focus is never serialized.");

            foreach (var species in new[] { "crow", "dove" })
            {
                foreach (var dpi in new[] { 1f, 1.5f, 2f })
                {
                    var motion = new BirdMotion(new() { ["species"] = species }, display with { Dpi = dpi }, 2, new(.5f, .7f), new(17));
                    var cues = new List<string>();
                    motion.Sound += cues.Add;
                    motion.Scritches(playPetSound: true, longHold: true);
                    check(motion.SpriteState == ScritchPose.Key && cues.SequenceEqual(["pet"]), $"{species} starts its distinct pose on the original sound at {dpi:P0}.");
                    var seconds = 0d;
                    var size = 96 * motion.Scale;
                    using var strip = new Bitmap(size * ScritchPose.Frames, size, PixelFormat.Format32bppPArgb);
                    using (var graphics = Graphics.FromImage(strip))
                        for (var frame = 0; frame < ScritchPose.Frames; frame++)
                        {
                            var clip = context.sprites.Definition(species, motion.SpriteState);
                            check(clip.Key == ScritchPose.Key, "The entire short animated pose stays within the hold response.");
                            context.sprites.Draw(graphics, clip, frame, motion.Scale, frame * size + 48 * motion.Scale, 86 * motion.Scale, 1, seconds);
                            motion.Tick(.1, false);
                            seconds += .1;
                        }
                    if (dpi == 1.5f) strip.Save(Path.Combine(suite, $"{species}-scritches.png"), ImageFormat.Png);
                    motion.Tick(.05, false);
                    check(motion.SpriteState == "pet_happy", "The bird returns to its normal happy pose.");
                }
            }
        }
        finally { context.ExitThread(); }

        using var reopened = new PreviewContext(store, suite, []);
        try
        {
            reopened.timer.Stop();
            check(!reopened.focusMode && !reopened.birds.Any(b => b.Motion.Focused) && SaveFile.Read(reopened.data, "petTipSeen", false),
                "Restart restores normal desktop behavior but remembers onboarding.");
        }
        finally { reopened.ExitThread(); }
    }
}
