namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    internal static void TestCompanion(string output, Action<bool, string> check)
    {
        const string removedChatLine = "crow/pair/1/1";
        var suite = Path.Combine(output, "arrivals-and-company");
        Directory.CreateDirectory(suite);
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        using (var firstRun = new PreviewContext(storage, suite, []))
        {
            try
            {
                firstRun.timer.Stop();
                var crow = firstRun.birds[0];
                var heron = firstRun.birds[1];
                firstRun.activeTime = 1.1;
                firstRun.AdvanceWelcome(true);
                check(crow.Speaking && !heron.Speaking && !firstRun.returnPending, "A fresh desktop introduces only the first bird to start.");
                crow.ClearSpeech();
                check(AwaitsFirstMeeting(crow.Motion), "A first hello cancelled before it appears does not mark the bird as introduced.");
                AdvanceGreeting(firstRun, crow);
                check(!AwaitsFirstMeeting(crow.Motion) && AwaitsFirstMeeting(heron.Motion) && !heron.Speaking &&
                    firstRun.bubbleProgress.Heard("crow", "crow/first_meeting/1"), "First introductions are presented and collected one at a time.");
                AdvanceGreeting(firstRun, heron);
                check(firstRun.motions.All(m => !AwaitsFirstMeeting(m)) && firstRun.welcomeQuietUntil >= firstRun.activeTime + 29 &&
                    !SaveFile.Read(storage.Load()["profiles"]![1], "welcomePending", false) &&
                    new BubbleProgress(storage.Load()).Heard("heron", "heron/first_meeting/1"),
                    "A first meeting survives restart and keeps other timed welcomes quiet for thirty seconds.");
                firstRun.AdvanceTips(true);
                crow.PresentSpeech(firstRun.clock.Elapsed.TotalSeconds, []);
                crow.ClearSpeech();
                firstRun.Add("dove");
                firstRun.timer.Stop();
                AdvanceGreeting(firstRun, firstRun.birds[2]);
                check(!AwaitsFirstMeeting(firstRun.motions[2]) && firstRun.bubbleProgress.Heard("dove", "dove/first_meeting/1"),
                    "A newly invited resident greets in an existing session.");
                firstRun.Remove(firstRun.birds[2]);
                foreach (var species in new[] { "crow", "heron" })
                for (var variant = 1; variant <= 2; variant++)
                    firstRun.bubbleProgress.Observe(species, $"{species}/return_visit/{variant}");
                firstRun.SaveCheckpoint();
            }
            finally { firstRun.ExitThread(); }
        }

        var legacy = storage.Load();
        legacy["bubbleGuide"]!["crow"]!["heard"]!.AsArray().Add(removedChatLine);
        storage.Write(legacy);

        using var reopened = new PreviewContext(storage, suite, []);
        try
        {
            reopened.timer.Stop();
            check(!reopened.bubbleProgress.Heard("crow", removedChatLine) && reopened.ReplayBubble("crow", removedChatLine) is null &&
                reopened.birds.All(bird => !bird.Speaking), "A collected chat line from an older save cannot be replayed.");
            check(reopened.returnPending && reopened.motions.All(b => !AwaitsFirstMeeting(b)), "Restart schedules a return line, without reintroducing saved birds.");
            reopened.activeTime = 2;
            reopened.AdvanceWelcome(true);
            var speaker = reopened.birds.Single(b => b.Speaking);
            var welcomeText = speaker.CurrentSpeech;
            var welcome = ItemCatalog.Shared.BubbleEntries(speaker.Motion.Species).SingleOrDefault(line =>
                line.Hint == "return_visit" && ItemCatalog.Localize(reopened.Language, line.Text) == welcomeText);
            var alreadyHeard = welcome is not null && reopened.bubbleProgress.Heard(speaker.Motion.Species, welcome.Id);
            speaker.PresentSpeech(reopened.clock.Elapsed.TotalSeconds, []);
            speaker.ClearSpeech();
            reopened.activeTime = reopened.nextWelcomeCheck + .01;
            reopened.AdvanceWelcome(true);
            check(!reopened.returnPending && reopened.birds.All(b => !b.Speaking) && welcome is not null && !alreadyHeard &&
                reopened.bubbleProgress.Heard(speaker.Motion.Species, welcome.Id) && reopened.bubbleProgress.Heard("crow", "crow/return_visit/1"),
                "A returning player hears a new welcome before repeats and keeps previously collected welcomes.");

            var evening = ItemCatalog.Shared.ReplayLine(reopened.Language, "heron", "heron/evening/3")!;
            var eveningBird = reopened.birds[1];
            reopened.Settings["bubbles"] = false;
            check(!reopened.Speak(eveningBird.Motion, "evening", line: evening) && !eveningBird.Speaking &&
                !reopened.bubbleProgress.Heard("heron", evening.Id), "Disabled bubbles cannot play or unlock an unheard check-in.");
            reopened.Settings["bubbles"] = true;
            var today = reopened.Today();
            var joined = reopened.motions[0].Profile;
            check(CompanionCalendar.Day(joined, today) == 1 && CompanionCalendar.Day(joined, today.AddDays(6)) == 7 &&
                !CompanionCalendar.EnsureJoined(joined, today.AddDays(9)), "A saved invitation keeps counting calendar days across offline time.");
            joined[CompanionCalendar.Joined] = CompanionCalendar.Key(today.AddDays(-6));
            speaker.Motion.Start("idle");
            check(reopened.SpeakWeekday(reopened.motions[0], today) &&
                reopened.birds[0].CurrentSpeech?.Contains("7") == true, "A milestone can be mentioned in the weekday greeting.");
            var todaySpeaker = reopened.birds[0];
            todaySpeaker.PresentSpeech(reopened.clock.Elapsed.TotalSeconds, []);
            todaySpeaker.ClearSpeech();
            check(CompanionCalendar.Greeted(storage.Load(), today) && !CompanionCalendar.Greeted(storage.Load(), today.AddDays(1)),
                "A presented weekday greeting is durable and eligible again on the next local date.");
            var area = reopened.display.Area;
            var dpi = reopened.display.Dpi;
            var (left, right) = (new PointF(area.Left + area.Width / 2f - 60 * dpi, area.Bottom - 30 * dpi),
                new PointF(area.Left + area.Width / 2f + 60 * dpi, area.Bottom - 30 * dpi));
            reopened.TestClickBursts(left, right, check);
            reopened.Settings[AmbientBubbles.Setting] = "off";
            foreach (var species in new[] { "heron", "crow" })
            {
                reopened.ChangeSpecies(reopened.birds[1], species);
                reopened.timer.Stop();
                var first = reopened.birds[0]; var second = reopened.birds[1];
                if (species == "crow") check(CompanionCalendar.Day(second.Motion.Profile, today) == 1,
                    "Switching species starts a new companion date.");
                Place(first, left); Place(second, right);
                first.Motion.Profile.Remove("welcomePending"); second.Motion.Profile.Remove("welcomePending");
                reopened.activeTime += 180;
                reopened.AdvanceCompany(1);
                reopened.activeTime += 1;
                reopened.AdvanceCompany(1);
                check(reopened.birds.All(bird => !bird.Speaking),
                    $"Nearby crow/{species} never start the retired pair chat, even after its old trigger interval.");
            }
        }
        finally { reopened.ExitThread(); }

        static void AdvanceGreeting(PreviewContext context, BirdSpriteWindow expected)
        {
            context.activeTime = context.nextWelcomeCheck + .01;
            context.AdvanceWelcome(true);
            expected.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
            expected.ClearSpeech();
        }
    }

    private static void Place(BirdSpriteWindow bird, PointF position)
    {
        bird.Motion.Drag(position);
        bird.Motion.Start("idle");
        bird.ClearSpeech();
    }

    private void TestClickBursts(PointF left, PointF right, Action<bool, string> check)
    {
        var taps = new BirdClicks();
        check(new[] { 0, .2, .4, .6, .8, 1 }.Select(taps.Tap).SequenceEqual(
            [ClickReaction.Greet, ClickReaction.Greet, ClickReaction.Pet, ClickReaction.Wait, ClickReaction.Wait, ClickReaction.Reply]),
            "One three-tap pet and one sixth-tap reply are part of the same burst.");
        check(new[] { 1.2, 2, 2.2, 2.4, 2.6, 2.8, 3 }.All(t => taps.Tap(t) == ClickReaction.Wait) &&
            new[] { 6, 6.2, 6.4 }.Select(taps.Tap).SequenceEqual([ClickReaction.Greet, ClickReaction.Greet, ClickReaction.Pet]),
            "Further taps stay quiet until three seconds without clicking.");
        check(taps.Tap(9.5) == ClickReaction.Greet && taps.Tap(9.7) == ClickReaction.Greet && taps.Tap(12.8) == ClickReaction.Greet,
            "Gaps longer than three seconds expire the old taps.");
        taps.Interrupt();
        check(taps.Tap(12.9) == ClickReaction.Greet && taps.Tap(13) == ClickReaction.Greet,
            "Interrupting a gesture prevents the next two taps from counting with old taps.");

        Settings["muted"] = true;
        Settings["autoCalls"] = false;
        var crow = birds[0]; var heron = birds[1];
        crow.Motion.ChangeRoaming("desktop");
        Place(crow, left); Place(heron, right);
        Tap(crow); Tap(heron); Tap(crow);
        check(!crow.HeartVisible && !heron.HeartVisible, "Taps on different birds are counted independently.");
        Tap(crow);
        check(crow.Motion.State == "pet_happy" && crow.HeartVisible && !heron.HeartVisible && UsesReaction(crow, "pet"),
            "The third click plays the pet animation, shows a heart, and uses pet dialogue only on the clicked bird.");
        var petSpeech = crow.CurrentSpeech;
        crow.Motion.Tick(.1, autonomous: false);
        Tap(crow); Tap(crow);
        check(crow.Motion.State == "pet_happy" && crow.HeartVisible && crow.Motion.Elapsed >= .1 && crow.CurrentSpeech == petSpeech,
            "The fourth and fifth clicks keep the existing pet reaction, including its bubble.");
        var perch = crow.Motion.Position;
        Tap(crow);
        AdvanceClickReplies();
        check(crow.Motion.State == "pet_happy" && crow.HeartVisible && crow.CurrentSpeech == petSpeech &&
            clickReplies.ContainsKey(crow.Motion.Id), "The sixth click waits for the pet bubble and keeps the heart.");
        Tap(crow);
        crow.ClearSpeech();
        AdvanceClickReplies();
        check(crow.Motion.State == "pet_happy" && crow.Motion.Position == perch && UsesReaction(crow, "repeat") &&
            !clickReplies.ContainsKey(crow.Motion.Id) && !UsesReaction(heron, "repeat"),
            "The reply plays once on the touched bird without moving it.");
        crow.ClearSpeech();
        Tap(crow);
        AdvanceClickReplies();
        check(!crow.Speaking, "Continued tapping does not queue another reply.");

        heron.Motion.TaskPose("eat", 1);
        Tap(heron); Tap(heron); Tap(heron);
        check(heron.Motion.State == "eat" && !heron.HeartVisible, "Tapping does not interrupt a bird that is eating.");
        Place(heron, right);
        Tap(heron); Tap(heron);
        check(!heron.HeartVisible, "Taps made during a meal do not carry over after it finishes.");

        Add("dove");
        timer.Stop();
        var dove = birds[^1];
        Place(dove, right);
        Tap(dove); Tap(dove);
        activeTime += .71;
        AdvanceVoices();
        check(cooBird == dove && coo?.Echo == true && !dove.HeartVisible, "Double clicking a dove still queues its echo.");
        Tap(dove);
        check(cooBird is null && dove.Motion.State == "pet_happy" && dove.HeartVisible && UsesReaction(dove, "pet"),
            "A third tap on the dove replaces the echo with a pet reaction and bubble.");
        Tap(dove); Tap(dove); Tap(dove);
        var eatingPerch = dove.Motion.Position;
        dove.ClearSpeech();
        AdvanceClickReplies();
        check(cooBird is null && dove.HeartVisible && dove.Motion.Position == eatingPerch && UsesReaction(dove, "repeat"),
            "The dove answers the sixth tap in place, without losing its heart or playing an idle coo.");
        Remove(dove);
        Interrupt(crow);
        Interrupt(heron);

        void Tap(BirdSpriteWindow bird) { activeTime += .15; ClickBird(bird); }
        bool UsesReaction(BirdSpriteWindow bird, string kind) => ItemCatalog.Shared.BubbleEntries(bird.Motion.Species).Any(
            e => e.Hint == kind && ItemCatalog.Localize(Language, e.Text) == bird.CurrentSpeech);
    }
}
