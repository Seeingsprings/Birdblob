namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private Companionship company = new();
    private BubbleProgress bubbleProgress = null!;
    private readonly Dictionary<string, double> affectionAgainAt = [];
    private readonly Dictionary<string, Queue<string>> dialogueHistory = [];
    private readonly Dictionary<string, (double At, string Event)> delayed = [];
    private readonly Dictionary<string, BirdClicks> clickBursts = [];
    private readonly Dictionary<string, double> clickReplies = [];
    private readonly Dictionary<string, ItemCatalog.DialogueLine> sparrowReplies = [];
    private readonly List<string> recentUnlocks = new(5);
    private double nextSave = 10, userQuietUntil;
    private bool petMode, settingsVisible;
    private const double FrameStep = 1d / 30;
    private DateOnly lastHouseDay;

    private void ResetClickBurst(BirdMotion motion)
    {
        if (clickBursts.TryGetValue(motion.Id, out var taps)) taps.Interrupt();
        clickReplies.Remove(motion.Id);
    }

    private void AdvanceClickReplies()
    {
        if (clickReplies.Count == 0) return;
        if (hidden || petMode || !SaveFile.Read(Settings, "bubbles", true))
        {
            clickReplies.Clear();
            return;
        }
        foreach (var bird in birds)
        {
            var motion = bird.Motion;
            if (!clickReplies.TryGetValue(motion.Id, out var expires)) continue;
            if (activeTime >= expires || items.IsBusy(motion) || bird.GestureInProgress)
                clickReplies.Remove(motion.Id);
            else if (!bird.Speaking && !desktopMenu.IsOpen && !settingsVisible && bird.Visible)
            {
                clickReplies.Remove(motion.Id);
                Speak(motion, "repeat");
            }
        }
    }

    private bool Speak(BirdMotion motion, string key, double minimum = 0, ItemCatalog.DialogueLine? line = null,
        int? priorityOverride = null, string? channel = null)
    {
        if (Window(motion) is not { } bird || !SaveFile.Read(Settings, "bubbles", true)) return false;
        if (!dialogueHistory.TryGetValue(motion.Id, out var history)) dialogueHistory[motion.Id] = history = new(3);
        line ??= ItemCatalog.Shared.Line(Language, motion.Species, key, itemRandom, history, id => bubbleProgress.Heard(motion.Species, id));
        if (line is null) return false;
        var priority = priorityOverride ?? (key switch
        {
            "idle" or "reflection" or "stare" => 0, "neck" or "retract" => 1,
            "first_meeting" or "return_visit" or "affection" => 2,
            "morning" or "midday" or "evening" or "weekday" => 0,
            _ when key.StartsWith("care_") || key.StartsWith("needs_") => 0,
            _ when key.StartsWith("thanks_") || key.StartsWith("content_") => 1,
            _ => 3
        });
        return bird.Speak(line.Text, Math.Max(minimum, SpeechSeconds(line.Text)), minimum > 0, priority, minimum, line.Id, channel);
    }

    private static double SpeechSeconds(string text) => Math.Clamp(2.3 + text.Length * .09, 2.5, 6);

    private void OnSpeechPresented(BirdSpriteWindow bird, string id)
    {
        if (RecordTip(id)) return;
        if (ContextGreetings.RecordPresented(data, id))
        {
            if (ContextGreetings.TryToken(ContextGreetings.Kind.Calendar, id, out var calendarDay) &&
                pendingCalendar is { } greeting && greeting.Day == calendarDay && greeting.Speaker == bird)
            {
                pendingCalendar = null;
                var newEntries = greeting.Entries.Where(e => !ContextGreetings.Heard(data, e.Id)).ToArray();
                if (ContextGreetings.Observe(data, greeting.Entries))
                {
                    foreach (var entry in newEntries) MarkRecent(entry.Id);
                    if (bubblePanel is { Visible: true }) bubblePanel.RefreshProgress();
                }
            }
            if (ContextGreetings.TryToken(ContextGreetings.Kind.Nightmare, id, out var morning))
                bird.Motion.Profile[ContextGreetings.Channel(ContextGreetings.Kind.Nightmare)] = CompanionCalendar.Key(morning);
            Save(report: false);
            return;
        }
        if (id.StartsWith("weekday/", StringComparison.Ordinal))
        {
            data[CompanionCalendar.LastWeekday] = id["weekday/".Length..];
            Save(report: false);
            return;
        }
        var species = bird.Motion.Species;
        if (id is "affection-unlock" or "affection-pet")
        {
            bird.Heart();
            affectionAgainAt[species] = activeTime + 300;
            if (id == "affection-unlock" && bubbleProgress.Celebrate(species)) Save(report: false);
            return;
        }
        if (dialogueHistory.TryGetValue(bird.Motion.Id, out var history))
        {
            if (history.Count == 3) history.Dequeue();
            history.Enqueue(id);
        }
        var firstMeeting = id.StartsWith($"{species}/first_meeting/", StringComparison.Ordinal) &&
            bird.Motion.Profile.Remove("welcomePending");
        if (id.StartsWith($"{species}/return_visit/", StringComparison.Ordinal)) returnPending = false;
        var heard = bubbleProgress.Observe(species, id);
        if (heard) MarkRecent(id);
        if (heard && bubblePanel is { Visible: true }) bubblePanel.RefreshProgress();
        var earnedHeart = heard && bubbleProgress.Pending(species);
        if (earnedHeart) RefreshBirdhouse();
        if (firstMeeting || earnedHeart) Save(report: false);
    }

    private void MarkRecent(string id)
    {
        recentUnlocks.Remove(id);
        recentUnlocks.Insert(0, id);
        if (recentUnlocks.Count > 5) recentUnlocks.RemoveAt(5);
    }

    private bool SpeakAffection(BirdMotion motion, bool first)
    {
        return Speak(motion, "affection", line: new(first ? "affection-unlock" : "affection-pet", AffectionLine(motion.Species)));
    }

    private string AffectionLine(string species) => species switch
        {
            "crow" => T("最亮的宝物？是你呀，嘎。", "最亮的寶物？是你呀，嘎。", "My brightest treasure? That’s you. Caw."),
            "heron" => T("……等等，是你。站我旁边吧。", "……等等，是你。站我旁邊吧。", "…Oh, it’s you. Come stand with me."),
            "gull" => T("一起去码头整点薯条吧", "一起去碼頭整點薯條吧", "Let’s go get fries at the pier together."),
            "sparrow" => T("现在你转过头，我也不躲啦。", "現在你轉過頭，我也不躲啦。", "You can turn around now. I won’t hop away."),
            _ => T("以前都是自己咕。现在有人听啦。", "以前都是自己咕。現在有人聽啦。", "I used to coo all by myself. Now someone’s listening.")
        };

    private void ConfigureMotion(BirdMotion motion)
    {
        motion.NeedsEnabled = SaveFile.Read(Settings, "needsEnabled", false);
        motion.Activity = Math.Clamp(SaveFile.Read(Settings, "activity", .6), 0, 1);
        motion.FallStrength = Math.Clamp(SaveFile.Read(Settings, "fallStrength", .5), 0, 1);
        motion.FallBounce = Math.Clamp(SaveFile.Read(Settings, "fallBounce", BirdMotion.DefaultFallBounce), 0, 1);
    }

    private static bool FreeToSpeak(BirdMotion motion, double time) =>
        motion.State is "idle" or "blink" or "look_around" or "stare" or "one_leg_stand" &&
        !motion.UserAction && !motion.TaskDriven && !motion.Airborne && motion.BusyUntil <= time;

    private bool CanSpeakOnDesktop(BirdSpriteWindow bird, string? continuing = null) =>
        !hidden && bird.Visible && bird != cooBird && !bird.GestureInProgress &&
        (!bird.Speaking || continuing is not null && bird.InSpeechChannel(continuing)) && FreeToSpeak(bird.Motion, activeTime);

    private bool CompanyAvailable(BirdMotion motion) =>
        !settingsVisible && !desktopMenu.IsOpen && birdhouse?.Visible != true &&
        Window(motion) is { } bird && bird != menuBird && CanSpeakOnDesktop(bird);

    private void TickMotion(BirdSpriteWindow bird, CaretSample? caret = null)
    {
        var motion = bird.Motion;
        if (bird.PausesMotion) return;
        var old = motion.State;
        var wasTask = motion.TaskDriven;
        motion.Tick(FrameStep);
        CompleteCaretRetreat(bird, old, caret);
        if (old == "sparrow_return" && motion.State == "idle" && sparrowReplies.Remove(motion.Id, out var reply))
            Speak(motion, "peek_return", line: reply);
        if (motion.State != old && !wasTask && !motion.TaskDriven)
        {
            motionDialogue.Remove(motion);
            var ended = old switch
            {
                "pet_happy" => 1, "walk" or "hop" or "neck_hold" or "neck_super_hold" => 2,
                "land" when !motion.DragLanding => 2, "sleep" or "crouch_hold" => 3, _ => -1
            };
            if (ended >= 0) company.Complete(motion, ended);
            var begins = motion.State switch
            {
                "walk" or "hop" or "takeoff" or "neck_extend" or "neck_super_extend" => 2,
                "sleep" or "crouch_down" => 3, _ => -1
            };
            if (begins >= 0) company.Begin(motion, begins, motion.UserAction);
            EntryDialogue(motion);
        }
    }

    private void EntryDialogue(BirdMotion motion)
    {
        if (motion.State == BirdTricks.Roach) { SpeakRoach(motion); return; }
        var key = motion.State switch
        {
            "walk" => "walk", "crouch_down" => "crouch", "sleep" => "sleep", "takeoff" => "takeoff", "fly" => "fly",
            "one_leg_stand" => "oneleg", "stare" => "stare", "neck_extend" or "neck_super_extend" => "neck",
            "neck_super_hold" => "super", "neck_retract" or "neck_super_retract" => "retract",
            "idle" when motion.DragLanding => "drop",
            "hop_stop" when motion.Species == "sparrow" => "hop_stop",
            "call" when motion.Species == "sparrow" && motion.UserAction => "sparrow_chirp",
            "wake_up" => LocalNow().Hour is < 7 or >= 19 ? "night_wake" : "wake",
            _ => null
        };
        if (key is not null)
        {
            // Let a flight have one thought, said either just before takeoff or in the air.
            if (!(motion.Species == "sparrow" && key == "takeoff" && itemRandom.Next(2) == 0 ||
                key == "fly" && Window(motion) is { Speaking: true }))
            {
                if (motion.UserAction || key == "drop") Speak(motion, key);
                else motionDialogue[motion] = (motion.State, key);
            }
        }
        if (motion.State == "idle") motion.ClearDragLanding();
    }

    private void PlaySparrowPeek(BirdSpriteWindow bird)
    {
        bird.FinishGesture(true);
        Interrupt(bird);
        StartSparrowReaction(bird.Motion, Cursor.Position.X);
    }

    private void StartSparrowReaction(BirdMotion motion, float cursorX)
    {
        motion.StartSparrowRetreat(cursorX);
        const string firstReply = "sparrow/peek_return/3";
        var catalog = ItemCatalog.Shared;
        var reply = !bubbleProgress.Heard("sparrow", firstReply)
            ? catalog.ReplayLine(Language, "sparrow", firstReply)
            : catalog.Line(Language, "sparrow", "peek_return", itemRandom,
                dialogueHistory.GetValueOrDefault(motion.Id), bubbleProgress.Heard);
        if (reply is not null) sparrowReplies[motion.Id] = reply;
    }

    private void Command(BirdSpriteWindow bird, string action)
    {
        bird.FinishGesture(true); Interrupt(bird);
        bird.Motion.Start(action, user: true);
        var intent = action is "sleep" or "crouch_down" ? 3 :
            action is "walk" or "hop" or "fly" or "neck_extend" or "neck_super_extend" ? 2 : -1;
        if (intent >= 0) company.Begin(bird.Motion, intent, user: true);
        EntryDialogue(bird.Motion);
    }

    private void SetPetMode(bool value)
    {
        CancelStories();
        petMode = value;
        if (!value) StopPetChase();
        foreach (var bird in birds)
        {
            if (!value && bird.InSpeechChannel(PetRequestSpeech)) bird.ClearSpeech();
            if (!value && bird.InSpeechChannel(PetTip)) bird.ClearSpeech();
            ResetClickBurst(bird.Motion); bird.PetMode = value;
        }
    }

    private void AdvanceCompany(double elapsed)
    {
        AdvanceClickReplies();
        if (delayed.Count > 0)
            foreach (var (id, entry) in delayed.ToArray())
            {
                if (entry.At > activeTime) continue;
                delayed.Remove(id);
                if (motions.Find(b => b.Id == id) is { } bird) Speak(bird, entry.Event);
            }
        var canSchedule = !focusMode && !desktopMenu.IsOpen && items.Lure?.Held != true && activeTime >= userQuietUntil && !birds.Any(b => b.GestureInProgress);
        var bubbles = SaveFile.Read(Settings, "bubbles", true);
        AdvanceWelcome(canSchedule && bubbles);
        AdvanceTips(canSchedule);
        var companyQuiet = canSchedule && activeTime >= welcomeQuietUntil;
        if (companyQuiet && bubbles)
            foreach (var motion in motions)
                if (bubbleProgress.Pending(motion.Species) && CompanyAvailable(motion) && SpeakAffection(motion, first: true)) break;
        if (!focusMode) company.Advance(elapsed, activeTime, motions, SaveFile.Read(Settings, "needsEnabled", false), bubbles,
            b => companyQuiet && CompanyAvailable(b), SpeakForCompany, LocalNow, data,
            (species, key) => ItemCatalog.Shared.HasUnheard(species, key, id => bubbleProgress.Heard(species, id)), () => SaveCheckpoint(),
            SpeakWeekday, companyQuiet ? TryContextGreeting : null);
        AdvanceTricks(companyQuiet);
        AdvanceRoutineSpeech(companyQuiet);
        if (activeTime >= nextSave)
        {
            nextSave = activeTime + 10; SaveCheckpoint();
        }
    }

    private DateTime LocalNow() => localClock?.Invoke() ?? (diagnostics is null || measurementMode ? DateTime.Now : DateTime.Today.AddHours(14));
    private DateOnly Today() => DateOnly.FromDateTime(LocalNow());

    private void StampCompanions()
    {
        var today = Today();
        var changed = false;
        foreach (var profile in Profiles) changed |= CompanionCalendar.EnsureJoined(profile!.AsObject(), today);
        if (changed) Save(report: false);
    }

    private void RefreshHouseDay()
    {
        if (houseView is not { IsDisposed: false }) return;
        var today = Today();
        if (today == lastHouseDay) return;
        lastHouseDay = today;
        RefreshBirdhouse();
    }

    private bool SpeakWeekday(BirdMotion bird, DateOnly day)
    {
        if (measurementMode || returnPending || motions.Any(AwaitsFirstMeeting) || birds.Any(b => b.Speaking)) return false;
        var week = day.DayOfWeek;
        var days = CompanionCalendar.Day(bird.Profile, day);
        return Speak(bird, "weekday", line: new("weekday/" + CompanionCalendar.Key(day), WeekdayLine(bird.Species, week, days)));
    }

    private string WeekdayLine(string species, DayOfWeek week, int days)
    {
        var dayName = "星期" + "日一二三四五六"[(int)week];
        var milestone = CompanionCalendar.Milestone(days);
        return week == DayOfWeek.Thursday && Language == "zh-CN"
            ? milestone
                ? $"星期四啦，陪你的第 {days} 天！V我50粒小米？不给也陪你，啾。"
                : "星期四啦，V我50粒小米？不给也陪你，啾。"
            : milestone ? T($"{dayName}，是我们一起的第 {days} 天呀。", $"{dayName}，是我們一起的第 {days} 天呀。",
                $"{week}, and day {days} together.") : species switch
            {
                "crow" => T($"{dayName}！今天也分你一点亮晶晶。", $"{dayName}！今天也分你一點亮晶晶。",
                    $"Happy {week}! I saved you a little sparkle."),
                "gull" => T($"{dayName}好呀。给你留了最脆的那根。", $"{dayName}好呀。給你留了最脆的那根。",
                    $"Happy {week}! I saved you the crispiest fry."),
                "heron" => T($"{dayName}了。来，在我旁边站一会儿。", $"{dayName}了。來，在我旁邊站一會兒。",
                    $"It’s {week}. Come stand with me for a bit."),
                "sparrow" => T($"{dayName}好呀！先蹦两下，剩下的慢慢来。", $"{dayName}好呀！先蹦兩下，剩下的慢慢來。",
                    $"Happy {week}! Two little hops to start. The rest can wait."),
                _ => T($"{dayName}呀。今天我们可以慢慢来，咕。", $"{dayName}呀。今天我們可以慢慢來，咕。",
                    $"It’s {week}. We can take it slow. Coo.")
            };
    }
    private bool SpeakForCompany(BirdMotion bird, string key, double minimum) =>
        key.StartsWith("content_", StringComparison.Ordinal) ? TryAmbientSpeech(bird, key, minimum: minimum)
            : Speak(bird, key, minimum);
    private bool SaveCheckpoint(bool report = false)
    {
        foreach (var motion in motions) motion.Remember();
        return Save(report);
    }

    private bool returnPending;
    private double nextWelcomeCheck = 1, welcomeQuietUntil = 6;

    private static bool AwaitsFirstMeeting(BirdMotion motion) => SaveFile.Read(motion.Profile, "welcomePending", false);

    private void AdvanceWelcome(bool canSchedule)
    {
        if (!canSchedule || measurementMode || activeTime < nextWelcomeCheck) return;
        nextWelcomeCheck = activeTime + .5;
        var introductions = motions.Where(AwaitsFirstMeeting).ToArray();
        if (!returnPending && introductions.Length == 0) return;
        if (birds.Any(b => b.Speaking)) return;
        var key = introductions.Length > 0 ? "first_meeting" : "return_visit";
        var catalog = ItemCatalog.Shared;
        var motion = introductions.Length > 0 ? introductions.FirstOrDefault(CompanyAvailable) :
            motions.Where(CompanyAvailable).OrderByDescending(b => catalog.HasUnheard(b.Species, key, bubbleProgress.Heard))
                .ThenBy(_ => itemRandom.Next()).FirstOrDefault();
        if (motion is null) return;
        var line = catalog.Line(Language, motion.Species, key, itemRandom, heard: bubbleProgress.Heard);
        if (line is null || !Speak(motion, key, line: line)) return;
        nextWelcomeCheck = activeTime + SpeechSeconds(line.Text) + .4;
        welcomeQuietUntil = activeTime + 30;
    }
}
