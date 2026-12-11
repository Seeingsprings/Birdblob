using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestSparrow(string output, Action<bool, string> check)
    {
        const string joke = "刚才那下是倒着打招呼。";
        const string jokeId = "sparrow/peek_return/3";
        var directory = Path.Combine(output, "sparrow-" + Guid.NewGuid().ToString("N"));
        var preview = new SaveFile(Path.Combine(directory, "preview"), sparrowPreview: true);
        var installed = new SaveFile(Path.Combine(directory, "test-profile"));
        // The release check can supply a copy previously opened by the archived rc.16 executable.
        var upgradeInput = Path.Combine(output, "rc16-profile", Path.GetFileName(installed.Pathname));
        if (File.Exists(upgradeInput))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(installed.Pathname)!);
            File.Copy(upgradeInput, installed.Pathname);
        }
        var originals = installed.Load();
        installed.Write(originals);
        check(preview.Load()["settings"]!["birds"]!.AsArray().Select(e => e!.GetValue<string>()).SequenceEqual(["crow", "heron", "sparrow"]) &&
            installed.Load()["profiles"]!.AsArray().Count == 2 && preview.Pathname != installed.Pathname,
            "The sparrow preview starts with three specific birds in a separate profile.");

        using var context = new PreviewContext(installed, directory, []);
        try
        {
            context.Settings["muted"] = true;
            var invite = context.InviteChoices(context.Add).Single(choice => choice.Text == context.SpeciesName("sparrow"));
            check(invite.Enabled && invite.Run is not null, "The normal desktop edition offers the sparrow in the invite menu.");
            invite.Run!();
            context.timer.Stop();
            var sparrow = context.birds[^1];
            var motion = sparrow.Motion;
            check(motion.Species == "sparrow" && context.BirdName(motion) == "栗栗", "Inviting the sparrow creates the named desktop companion.");
            check(context.FeedChoice(sparrow).Children?.Select(choice => choice.Text).ToHashSet().SetEquals(
                ["谷粒", "浆果", "小虫", "燕麦片", "葵花籽仁"]) == true,
                "The sparrow's feed menu contains all five compatible snacks.");
            context.Rename(sparrow, "小栗");
            context.SetRoaming(sparrow, "bottom");
            var saved = installed.Load();
            check(SaveFile.Read(saved["profiles"]![2], "nickname", "") == "小栗" &&
                SaveFile.Read(saved["profiles"]![2], "roaming", "") == "bottom" &&
                Enumerable.Range(0, 2).All(i => SaveFile.Read(originals["profiles"]![i], "id", "") == SaveFile.Read(saved["profiles"]![i], "id", "")),
                "Sparrow nickname and roaming survive reload without changing existing companion IDs.");
            check(Enumerable.Range(0, 2).All(i => SaveFile.Read(originals["profiles"]![i], "nickname", "") ==
                    SaveFile.Read(saved["profiles"]![i], "nickname", "")) &&
                JsonNode.DeepEquals(originals["collection"], saved["collection"]) &&
                JsonNode.DeepEquals(originals["bubbleGuide"], saved["bubbleGuide"]),
                "Inviting the sparrow preserves existing nicknames, collection, and bubble progress.");

            var origin = motion.FitRoaming(new(motion.Area.Left + motion.Area.Width / 2f, motion.Area.Bottom));
            var cursor = origin.X + 10 * motion.Dpi;
            Place(sparrow, origin);
            var presented = new List<string>();
            sparrow.SpeechPresented += (_, id) => presented.Add(id);
            Tap(3);
            check(sparrow.HeartVisible && motion.State == "pet_happy", "Three sparrow taps show a petting heart.");
            Tap(3);
            check(sparrow.HeartVisible && motion.State == "pet_happy" && motion.Position == origin,
                "Six taps keep the sparrow in place and leave the pet heart visible.");
            var peek = context.BirdMenu(sparrow).Single(choice => choice.Text == "躲猫猫");
            peek.Run!();
            check(motion.State == "sparrow_retreat" && !sparrow.Speaking,
                "The manual Peekaboo action starts the retreat and saves the joke for the return.");

            Advance(5);
            Tap(1);
            check(motion.State == "sparrow_retreat" && motion.Elapsed > 0 && motion.Position.X != origin.X && motion.Position.Y < origin.Y && !sparrow.Speaking,
                "The retreat moves away and lifts off even if another tap arrives.");
            Advance(6);
            check(motion.State == "sparrow_peek" && motion.Facing == Math.Sign(origin.X - motion.Position.X) && !sparrow.Speaking,
                "The sparrow pauses at the far perch and turns back before jumping home.");
            Advance(22);
            check(motion.State == "idle" && motion.Position == origin && sparrow.CurrentSpeech == joke &&
                presented.SequenceEqual([jokeId]) && context.bubbleProgress.Heard("sparrow", jokeId),
                "The completed return speaks the requested joke exactly once and collects it in the guide.");
            check(context.SaveCheckpoint() && new BubbleProgress(installed.Load()).Heard("sparrow", jokeId), "The collected joke survives a restart.");
            sparrow.ClearSpeech();
            context.activeTime = Math.Max(context.activeTime, motion.BusyUntil);
            check(context.ReplayBubble("sparrow", jokeId) is null && sparrow.CurrentSpeech == joke, "The Birdhouse can replay the sparrow’s collected joke.");

            context.activeTime += 4;
            peek.Run!();
            var previous = presented.Count;
            Advance(34);
            check(presented.Count == previous + 1 && presented[^1] != jokeId, "The next retreat uses one different, unheard reaction bubble.");

            context.activeTime += 4;
            peek.Run!();
            Advance(4);
            context.Interrupt(sparrow);
            motion.Drag(origin);
            Advance(40);
            check(motion.Dragging && !context.sparrowReplies.ContainsKey(motion.Id) && !sparrow.Speaking,
                "Dragging interrupts the reaction and discards pending speech.");

            Place(sparrow, origin);
            context.SyncAmbientSpeech();
            context.nextAmbientSpeechAt = context.activeTime + 30;
            motion.Start("walk");
            context.EntryDialogue(motion);
            context.AdvanceRoutineSpeech(available: true);
            check(!sparrow.Speaking, "Unprompted sparrow movements wait for the next quiet moment to talk.");
            context.Command(sparrow, "walk");
            check(sparrow.Speaking, "A request to walk still receives an immediate response.");

            void Tap(int count)
            {
                for (var i = 0; i < count; i++)
                {
                    context.activeTime += .12;
                    context.InteractClick(sparrow, realClick: true, pointerX: cursor);
                }
            }

            void Advance(int count)
            {
                for (var i = 0; i < count; i++)
                {
                    context.activeTime += FrameStep;
                    context.TickMotion(sparrow);
                    sparrow.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                }
            }
        }
        finally { context.ExitThread(); }

        using (var reopened = new PreviewContext(installed, directory, []))
        {
            check(reopened.birds.Count == 3 && reopened.birds[^1].Motion.Species == "sparrow" &&
                reopened.BirdName(reopened.birds[^1].Motion) == "小栗", "Sparrow returns with its own nickname when the desktop app reopens.");
            reopened.ExitThread();
        }

        var display = new DisplayTarget("sparrow-edge", new(-720, 0, 720, 480), 1.5f);
        var edge = new BirdMotion(new() { ["species"] = "sparrow", ["roaming"] = "bottom" }, display, 2, new(1, 1), new(44));
        var edgeOrigin = edge.Position;
        edge.StartSparrowRetreat(edgeOrigin.X - 15);
        var frames = Enumerable.Range(0, 35).Select(_ => { edge.Tick(FrameStep, false); return edge.Position; }).ToArray();
        check(frames.All(p => p.X == edgeOrigin.X && display.Area.Contains(Point.Round(p))) &&
            frames.Any(p => p.Y < edgeOrigin.Y) && edge.Position == edgeOrigin && edge.State == "idle",
            "When boxed in at a screen edge the sparrow startles in place and still settles safely.");
        check(ItemCatalog.Shared.Foods.Single(f => f.Id == "grain").EdibleBy.Contains("sparrow"), "The sparrow accepts grain.");

    }
}
