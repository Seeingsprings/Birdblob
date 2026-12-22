using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private static bool IsHeronSatisfaction(string id) => id.StartsWith("heron/scritches_content/", StringComparison.Ordinal) ||
        id is "heron/pet/kind" or "heron/pet/joke";

    internal static void TestPlayfulActions(string output, Action<bool, string> check)
    {
        var suite = Path.Combine(output, "playful-actions");
        var storage = new SaveFile(Path.Combine(suite, "profile"));
        var save = SaveFile.Defaults();
        var settings = save["settings"]!.AsObject();
        settings["language"] = "zh-TW";
        settings["muted"] = true;
        settings["autoCalls"] = false;
        save["profiles"]![0]!["nickname"] = "小黑寶";
        foreach (var profile in save["profiles"]!.AsArray()) profile!.AsObject().Remove("welcomePending");
        save["collection"]!.AsArray().Add(new JsonObject { ["kind"] = "coin", ["count"] = 4 });
        const string collectedLine = "crow/click/1";
        new BubbleProgress(save).Observe("crow", collectedLine);
        storage.Write(save);
        var migrated = storage.Load();
        var expected = save.DeepClone();
        expected["settings"]!["language"] = "zh-CN";
        check(JsonNode.DeepEquals(migrated, expected) && migrated["version"]!.GetValue<int>() == 2,
            "An old Windows Traditional Chinese profile changes only the locale, keeping its nickname, collection and guide.");

        var thursday = new DateTime(2026, 12, 3, 14, 0, 0);
        using (var context = new PreviewContext(storage, suite, []))
        {
            try
            {
                context.timer.Stop();
                context.returnPending = false;
                context.localClock = () => thursday;
                var crow = context.birds[0];
                var heron = context.birds[1];
                var day = DateOnly.FromDateTime(thursday);
                crow.Motion.Profile[CompanionCalendar.Joined] = CompanionCalendar.Key(day.AddDays(-6));
                check(context.SpeakWeekday(crow.Motion, day) && crow.CurrentSpeech is { } line &&
                    line.Contains("第 7 天") && line.Contains("V我50"), "Thursday combines its joke and a companion milestone.");
                crow.PresentSpeech(context.clock.Elapsed.TotalSeconds, []);
                crow.ClearSpeech();
                check(CompanionCalendar.Greeted(storage.Load(), day) && !heron.Speaking,
                    "The whole flock shares the persisted Thursday greeting slot.");
                context.Settings["language"] = "en";
                check(context.SpeakWeekday(heron.Motion, day) && heron.CurrentSpeech is { } english &&
                    english.Contains("Thursday") && !english.Contains("V我50"), "English retains the ordinary weekday greeting.");
                heron.ClearSpeech();
                context.Settings["language"] = "zh-CN";

                TapPet(crow, "摸摸");
                check(context.petMode && context.birds.All(b => b.PetMode) && !crow.HeartVisible,
                    "The bird's Pet menu toggles the whole flock, without petting once on activation.");
                check(context.TrayMenu().Single(choice => choice.Text == "摸摸模式").Checked, "The tray reflects the shared mode.");
                TapPet(heron, "结束摸摸");
                check(!context.petMode && context.birds.All(b => !b.PetMode), "Another bird's menu can end the mode.");
                foreach (var dpi in new[] { 1f, 1.5f, 2f })
                    check(context.sprites.Palm(dpi).Handle != IntPtr.Zero && context.sprites.Palm(dpi) != Cursors.Hand,
                        $"The custom palm loads at {dpi:P0} scale.");

                var area = context.display.Area;
                var sample = new PointF(area.Left + area.Width * .5f, area.Top + area.Height * .7f);
                Place(heron, sample);
                heron.Motion.ChangeRoaming("nearby");
                heron.Motion.Start("idle");
                heron.Render(context.clock.Elapsed.TotalSeconds);
                var screen = Point.Round(heron.Motion.Position);
                var px = heron.Motion.Scale;
                var torso = new Point(screen.X, screen.Y - 20 * px);
                var empty = new Point(screen.X, screen.Y - 78 * px);
                check(heron.OnBody(torso) && !heron.OnBody(empty),
                    "The displayed atlas exposes the torso but not the transparent portion of the window.");
                var moved = new Point(torso.X + 5 * px, torso.Y);
                var petTime = context.clock.Elapsed.TotalSeconds;
                heron.Render(petTime);
                var petSounds = new List<string>();
                var spoken = new List<string>();
                heron.Motion.Sound += petSounds.Add;
                heron.SpeechPresented += (_, id) => spoken.Add(id);
                TapPet(heron, "摸摸");
                SendAt(0x200, 0, empty);
                check(heron.Cursor == Cursors.Arrow, "Transparent pixels use the normal pointer in Pet mode.");
                SendAt(0x200, 0, torso);
                check(heron.Cursor == context.sprites.Palm(heron.Motion.Dpi) && petSounds.Count == 0 && !heron.HeartVisible,
                    "Hover shows the palm over the bird and doesn't pet it.");
                var perchBeforePet = heron.Motion.Position;
                SendAt(0x201, 1, torso);
                SendAt(0x202, 0, torso);
                check(petSounds.SequenceEqual(["pet-hum"]) && heron.HeartVisible && heron.Motion.State == "pet_happy" &&
                    heron.Speaking && spoken.Count == 0 && heron.Clicks == 0 && !heron.CallNoteVisible,
                    "A single click pets the bird and immediately hums, with a heart and a scritches line.");
                AdvancePet(1.8);
                check(petSounds.SequenceEqual(["pet-hum"]) && !heron.HeartVisible && spoken.Single().StartsWith("heron/scritches/"),
                    "A released click does not repeat its hum or play the old chime.");

                SendAt(0x201, 1, empty);
                SendAt(0x200, 1, torso);
                AdvancePet(1.4);
                SendAt(0x202, 0, torso);
                check(petSounds.Count == 1 && !heron.HeartVisible, "A press starting on a transparent pixel cannot pet the bird.");

                SendAt(0x201, 1, torso);
                AdvancePet(.5);
                check(petSounds.Count == 2 && heron.HeartVisible && spoken.Count == 2, "A short hold starts a fresh pet and does not spam sound.");
                SendAt(0x202, 0, torso);
                AdvancePet(1.4);
                check(petSounds.Count == 2, "Releasing a short hold stops feedback.");

                SendAt(0x201, 1, torso);
                AdvancePet(1.3);
                check(petSounds.Count == 4 && heron.HeartVisible, "A stationary hold repeats the hum after a short pause.");
                check(heron.Speak("Waiting for the first bubble to finish.", 6, id: "test/first"),
                    "A long first bubble can still be in progress when the satisfaction cue begins.");
                AdvancePet(1.6);
                check(!petSounds.Contains("pet"), "The ordinary pet sound waits for three seconds of contact.");
                var beforeDelight = petSounds.Count;
                AdvancePet(.2);
                check(petSounds.Count == beforeDelight + 1 && petSounds[^1] == "pet" && heron.HeartVisible &&
                    !spoken.Any(IsHeronSatisfaction) && !heron.CallNoteVisible,
                    "The three-second hold plays the original pet sound, refreshes the heart and waits for the first bubble.");
                AdvancePet(4.3);
                check(petSounds.Count(cue => cue == "pet") == 1 && heron.Motion.State == "pet_happy" &&
                    IsHeronSatisfaction(spoken[^1]) && context.bubbleProgress.Heard("heron", spoken[^1]),
                    "The satisfaction bubble follows the first and only unlocks when displayed; the original pet sound plays once.");
                SendAt(0x202, 0, torso);

                SendAt(0x201, 1, torso);
                AdvancePet(2.4);
                var beforeOutside = petSounds.Count;
                SendAt(0x200, 1, empty);
                AdvancePet(.8);
                check(petSounds.Count == beforeOutside, "Holding over transparency stops feedback and breaks contact.");
                SendAt(0x200, 1, torso);
                check(heron.Speak("Another long first bubble.", 5, id: "test/second"), "The second hold has a pending dialogue.");
                AdvancePet(2.9);
                check(petSounds.Count(cue => cue == "pet") == 1, "Returning to the body starts a new continuous three-second interval.");
                AdvancePet(.2);
                check(petSounds.Count(cue => cue == "pet") == 2, "The same press can reach three seconds after contact restarts.");
                SendAt(0x202, 0, torso);
                context.AdvancePetChase(empty, FrameStep);
                SendAt(0x200, 1, empty);
                AdvancePet(2.4);
                check(spoken.Count(IsHeronSatisfaction) == 1,
                    "Leaving before queued satisfaction dialogue starts discards it, even after releasing on the bird.");

                context.Settings["bubbles"] = false;
                var beforeSilent = spoken.Count;
                SendAt(0x201, 1, torso);
                AdvancePet(3.2);
                check(heron.HeartVisible && petSounds[^1] == "pet" && spoken.Count == beforeSilent && !heron.Speaking,
                    "With muted audio and bubbles disabled, the hold still produces the happy interaction without showing a line.");
                SendAt(0x202, 0, torso);
                context.Settings["bubbles"] = true;
                var lastHum = petSounds.Count;
                AdvancePet(1.8);
                check(petSounds.Count == lastHum && heron.Motion.Position == perchBeforePet && heron.Drags == 0,
                    "Releasing stops the hum and a press in Pet mode never moves the bird.");
                SendAt(0x201, 1, torso);
                TapPet(heron, "结束摸摸");
                AdvancePet(1.8);
                SendAt(0x202, 0, torso);
                check(petSounds.Count == lastHum + 1 && !heron.GestureInProgress && heron.Clicks == 0,
                    "Leaving Pet mode cancels a held press without passing it through as an ordinary click.");
                SendAt(0x201, 1, torso);
                SendAt(0x200, 1, new(moved.X + 5 * px, moved.Y));
                SendAt(0x202, 0, moved);
                check(heron.Drags == 1 && heron.Motion.Position.X > perchBeforePet.X && petSounds.Count == lastHum + 1,
                    "Leaving Pet mode restores ordinary dragging.");

                void AdvancePet(double seconds)
                {
                    for (var i = 0; i < (int)Math.Round(seconds / FrameStep); i++)
                    {
                        context.TickMotion(heron);
                        heron.Render(petTime += FrameStep);
                        heron.PresentSpeech(petTime, []);
                    }
                }

                Place(heron, sample);
                heron.Motion.ChangeRoaming("nearby");
                heron.Motion.Start("idle");
                heron.ClearHeart();
                heron.ClearSpeech();
                heron.Render(petTime);
                TapPet(heron, "摸摸");
                petSounds.Clear();
                PetClick();
                PetClick(0x203); // WM_LBUTTONDBLCLK is a press when Windows combines two clicks.
                check(petSounds.SequenceEqual(["pet-hum", "pet-hum"]), "Two quick clicks only hum.");
                PetClick();
                check(petSounds.SequenceEqual(["pet-hum", "pet-hum", "pet-hum", "pet"]) && !heron.CallNoteVisible,
                    "The third click plays the same original pet sound as a three-second hold.");
                PetClick();
                AdvancePet(3.1);
                PetClick();
                PetClick();
                check(petSounds.Count(cue => cue == "pet") == 1, "Slow clicks do not carry over into the next burst.");
                TapPet(heron, "结束摸摸");
                heron.Motion.Start("idle");
                heron.ClearHeart();
                heron.ClearSpeech();

                void PetClick(uint down = 0x201)
                {
                    SendAt(down, 1, torso);
                    SendAt(0x202, 0, torso);
                    AdvancePet(.1);
                }

                var heronMenu = context.BirdMenu(heron);
                var cockroach = heronMenu.Single(choice => choice.Text == "蟑螂");
                check(cockroach is { Children: null, Run: not null } &&
                    heronMenu.All(choice => choice.Text is not ("特殊动作" or "67" or "企鹅")) &&
                    context.BirdMenu(crow).All(choice => choice.Text != "蟑螂"),
                    "Cockroach is a direct menu command only for the night heron.");
                check(!context.sprites.Definitions.Any(clip => clip.Key == "special_penguin") &&
                    !typeof(BirdAudio).Assembly.GetManifestResourceNames().Any(name => name.StartsWith("audio/special-67-")),
                    "The penguin atlas and six-seven WAVs are no longer embedded.");
                context.activeTime = 25;
                crow.Motion.Start("idle");
                heron.Motion.Activity = 0; // Only the crow can be selected by the spontaneous dance.
                context.SyncAmbientSpeech();
                check(context.nextAmbientSpeechAt - context.activeTime is >= 90 and <= 150 &&
                    context.nextDanceAt - context.activeTime is >= 480 and <= 900,
                    "Old saves default to the Normal flock speech and dance intervals.");
                context.nextDanceAt = context.nextAmbientSpeechAt = 0;
                crow.Speak("an existing conversation");
                context.AdvanceTricks(available: true);
                check(crow.CurrentSpeech == "an existing conversation" && !crow.Motion.TrickInProgress,
                    "A due dance waits for an existing bubble.");
                crow.ClearSpeech();
                context.localClock = () => thursday.Date.AddHours(7).AddSeconds(-1);
                context.AdvanceTricks(available: true);
                check(!crow.Motion.TrickInProgress, "The dance cannot start before 07:00 local time.");
                var voice = new List<string>();
                crow.Motion.Sound += voice.Add;
                var feet = crow.Motion.Position;
                var dancePaint = petTime;
                crow.Render(dancePaint);
                crow.ClearCallNote();
                context.localClock = () => thursday.Date.AddHours(7);
                context.AdvanceTricks(available: true);
                context.AdvanceRoutineSpeech(available: true);
                crow.Render(dancePaint);
                var danceBubbles = new List<Rectangle>();
                crow.PresentSpeech(dancePaint, danceBubbles);
                check(crow.Motion.State == BirdTricks.SixSeven && crow.Motion.Elapsed == 0 && danceBubbles.Count == 1 &&
                    crow.CurrentSpeech == "67！" && !heron.Speaking && context.nextAmbientSpeechAt == 0,
                    "67 wins the next idle slot and its bubble presents in the first dance frame, even with automatic calls off.");
                for (var i = 0; i < 45; i++)
                {
                    context.TickMotion(crow);
                    check(crow.Motion.Position == feet, "All sway frames leave the feet planted.");
                    if (i == 9 || i == 27)
                    {
                        crow.Render(dancePaint + i * FrameStep);
                        check(!crow.CallNoteVisible, "67 never emits a call note.");
                        crow.SaveFrame(Path.Combine(suite, i == 9 ? "67-left.png" : "67-right.png"));
                    }
                }
                check(voice.Count == 0 && crow.Motion.State == "idle", "67 is silent and returns to idle.");
                crow.ClearSpeech();

                var roachPaint = dancePaint + BirdTricks.DanceDuration;
                heron.Render(roachPaint);
                cockroach.Run!();
                var anchor = heron.Motion.Home;
                var start = heron.Motion.Position;
                heron.Render(roachPaint);
                heron.SaveFrame(Path.Combine(suite, "roach-start.png"));
                for (var i = 0; i < 5; i++) context.TickMotion(heron);
                heron.Render(roachPaint + 5 * FrameStep);
                heron.SaveFrame(Path.Combine(suite, "roach.png"));
                var roachLine = heron.CurrentSpeech;
                check(heron.Motion.State == BirdTricks.Roach && heron.Motion.Position.X != start.X &&
                    heron.Motion.Position.Y < start.Y && heron.Motion.Home == anchor && heron.InSpeechChannel(TrickSpeech) &&
                    ItemCatalog.Shared.BubbleEntries("heron").Any(line => line.Hint == "roach_start" && line.Text[0] == roachLine),
                    "The manual menu sends the heron diagonally and says one of its scuttle lines at the start.");
                var interrupted = heron.Motion.Position;
                context.DropNear(heron, "fish");
                check(!heron.Motion.TrickInProgress && !heron.InSpeechChannel(TrickSpeech) &&
                    heron.Motion.Position == interrupted && heron.Motion.Home == heron.Motion.Fit(interrupted),
                    "Feeding interrupts the trick where it is and leaves the old perch behind.");
                context.items.Reset();

                context.activeTime = 40;
                crow.Motion.Start("idle");
                heron.Motion.Start("idle");
                foreach (var bird in context.birds) { bird.ClearSpeech(); bird.Motion.Activity = .6; }
                var intervals = new[] { ("occasional", 180, 300, 960, 1800), ("frequent", 30, 60, 240, 480),
                    ("normal", 90, 150, 480, 900) };
                foreach (var (name, min, max, danceMin, danceMax) in intervals)
                {
                    context.Settings[AmbientBubbles.Setting] = name;
                    context.SyncAmbientSpeech();
                    check(context.nextAmbientSpeechAt - context.activeTime >= min && context.nextAmbientSpeechAt - context.activeTime <= max &&
                        context.nextDanceAt - context.activeTime >= danceMin && context.nextDanceAt - context.activeTime <= danceMax,
                        $"The {name} setting reschedules both clocks within their specified ranges.");
                }
                context.nextAmbientSpeechAt = 0;
                context.AdvanceRoutineSpeech(available: true);
                var firstSpeaker = context.birds.Single(b => b.Speaking);
                firstSpeaker.ClearSpeech();
                context.AdvanceRoutineSpeech(available: true);
                check(context.birds.All(b => !b.Speaking), "One line consumes the whole flock's idle slot.");
                context.activeTime = context.nextAmbientSpeechAt + .01;
                context.AdvanceRoutineSpeech(available: true);
                check(context.birds.Single(b => b.Speaking) != firstSpeaker, "The next flock slot can go to another available bird.");
                foreach (var bird in context.birds) bird.ClearSpeech();
                context.Settings[AmbientBubbles.Setting] = "off";
                context.localClock = () => thursday.Date.AddHours(19);
                context.AdvanceTricks(available: true);
                check(!heron.Motion.TrickInProgress, "Automatic tricks don't start at 19:00.");
                context.localClock = () => thursday;
                foreach (var roam in new[] { "nearby", "bottom", "desktop" })
                {
                    heron.Motion.ChangeRoaming(roam);
                    heron.Motion.Start("idle");
                    heron.Motion.Start(BirdTricks.Roach);
                    context.activeTime += 1800;
                    context.AdvanceTricks(available: true);
                    check(!heron.Motion.TrickInProgress, $"Automatic corner runs do not start in {roam} mode.");
                }
                context.AdvanceRoutineSpeech(available: true);
                check(!crow.Motion.TrickInProgress && !heron.Motion.TrickInProgress && !heron.Speaking &&
                    double.IsPositiveInfinity(context.nextDanceAt) && double.IsPositiveInfinity(context.nextAmbientSpeechAt),
                    "Off silences ambient speech and 67; the desktop heron does not run without a command.");
                cockroach.Run!();
                check(heron.Motion.State == BirdTricks.Roach && heron.Speaking, "The menu still runs and speaks when automatic bubbles are off.");
                context.HideBirds();
                check(context.motions.All(m => !m.TrickInProgress) && context.birds.All(b => !b.Speaking),
                    "Hiding stops an unfinished manual performance.");

                void TapPet(BirdSpriteWindow bird, string title) => context.BirdMenu(bird).Single(c => c.Text == title).Run!();
                void SendAt(uint message, nint button, Point point) => SendMouse(heron, message, button, heron.PointToClient(point));
            }
            finally { context.ExitThread(); }
        }

        using (var restarted = new PreviewContext(storage, suite, []))
        {
            try
            {
                restarted.timer.Stop();
                restarted.returnPending = false;
                restarted.localClock = () => thursday;
                restarted.activeTime = 35;
                restarted.data["greetings"] = new JsonObject { ["midday"] = "2030-01-01" };
                restarted.AdvanceCompany(1);
                check(restarted.motions.All(b => !AwaitsFirstMeeting(b)) && restarted.birds.All(b => !b.Speaking) &&
                    restarted.Language == "zh-CN" && restarted.bubbleProgress.Heard("crow", collectedLine),
                    "Restart keeps the migrated profile and doesn't repeat Thursday's bubble.");
            }
            finally { restarted.ExitThread(); }
        }

        TestCornerDash(suite, check);
        TestPetChase(suite, check);
    }
}
