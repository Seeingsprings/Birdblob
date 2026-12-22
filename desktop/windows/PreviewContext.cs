using Microsoft.Win32;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Timer = System.Windows.Forms.Timer;

namespace Birdblob.Windows;

internal sealed partial class PreviewContext : ApplicationContext
{
    private readonly SaveFile storage;
    private readonly string? diagnostics;
    private readonly NotifyIcon tray;
    private readonly Stream iconStream = Sprites.Open("tray.ico");
    private readonly Icon icon;
    private readonly Sprites sprites = new();
    private readonly List<BirdSpriteWindow> birds = [];
    private readonly List<BirdMotion> motions = [];
    private readonly List<Rectangle> occupiedSpeech = new(SaveFile.MaxBirds);
    private readonly Dictionary<int, ItemWindow> itemWindows = [];
    private readonly HashSet<int> paintedItems = [];
    private readonly BirdItems items;
    private readonly Random itemRandom;
    private readonly Random random;
    private readonly Random voiceRandom;
    private readonly AmbientVoice ambient;
    private readonly BirdAudio audio = new();
    private BirdSpriteWindow? cooBird;
    private CooPhrase? coo;
    private double activeTime, nextAmbient;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly Timer timer = new();
    private JsonObject data;
    private DisplayTarget display;
    private double last, carry, nextReport, nextTrim;
    private readonly int exitAfter;
    private readonly bool measurementMode;
    private readonly bool visualCheck;
    private bool visualCaptured;
    private readonly bool narrowVisual;
    private readonly int visualSettingsSection;
    private readonly string measurementPanel = "desktop";
    private readonly bool measurePanelCycling;
    private int measurementCycles;
    private double nextMeasurementCycle = 3;
    private bool measurementPanelOpened;
    private volatile bool displayChanged;
    private bool hidden, rebuilding, exiting;

    internal PreviewContext(SaveFile storage, string? diagnostics, string[] args, JsonObject? initialData = null)
    {
        this.diagnostics = diagnostics;
        this.storage = storage;
        random = diagnostics is null ? new() : new(8714);
        voiceRandom = diagnostics is null ? new() : new(197);
        itemRandom = diagnostics is null ? new() : new(482);
        ambient = new(voiceRandom);
        display = DisplayTarget.From(Screen.PrimaryScreen ?? Screen.AllScreens[0]);
        data = initialData ?? storage.Load();
        bubbleProgress = new(data);
        items = new(itemRandom, () => Collection);
        items.ExternalBusy = motion => birds.Any(b => b.Motion == motion && (b.GestureInProgress || b == cooBird ||
            motion.TrickInProgress || b.InSpeechChannel(ContextGreetings.Channel(ContextGreetings.Kind.Nightmare))));
        items.StartShineJoke = StartShineJoke;
        items.FinishShineJoke = FinishShineJoke;
        items.Sound += (motion, sound) => { if (Window(motion) is { } bird) Play(bird, sound); };
        items.Dialogue += (motion, key, seconds, sticky, automatic) =>
        {
            if (Window(motion) is not { } bird) return;
            if (key.Length == 0)
            {
                if (!bird.InSpeechChannel(TrickSpeech)) bird.ClearSpeech();
            }
            else if (automatic) TryAmbientSpeech(motion, key);
            else Speak(motion, key, sticky || key == "fries_notice" ? seconds : 0);
        };
        items.Claimed += motion => company.Cancel(motion.Id);
        items.Satisfied += (motion, need, user) => company.Complete(motion, need, user);
        items.Collected += () =>
        {
            if (!Save()) Collection.RemoveAt(Collection.Count - 1);
            treasurePanel?.RefreshShelf();
        };
        exitAfter = (diagnostics is not null || Program.LocalPreview) && int.TryParse(Argument(args, "exit-after"), out var limit) ? limit : 0;
        measurementMode = diagnostics is not null && args.Contains("--measure-memory");
        measurePanelCycling = measurementMode && args.Contains("--measure-panel-cycling");
        visualCheck = measurementMode && args.Contains("--visual-check");
        narrowVisual = visualCheck && args.Contains("--narrow-ui");
        if (visualCheck && int.TryParse(Argument(args, "settings-section"), out var section)) visualSettingsSection = section;
        if (measurementMode && Argument(args, "measurement-panel") is var requested && requested is "settings" or "birdhouse" or "collection" or "bubble-guide")
            measurementPanel = requested;
        if (diagnostics is not null && int.TryParse(Argument(args, "birds"), out var count))
        {
            if (count is < 0 or > SaveFile.MaxBirds) throw new ArgumentOutOfRangeException(nameof(count));
            Profiles.Clear();
            Settings["birds"] = new JsonArray();
            for (var i = 0; i < count; i++) AppendProfile(SaveFile.Species[i % SaveFile.Species.Length]);
        }
        if (measurementPanel == "collection") SeedCollectionForMeasurement();
        if (measurementPanel == "bubble-guide")
            foreach (var species in SaveFile.Species)
                foreach (var line in ItemCatalog.Shared.BubbleEntries(species).Take(6).Where((_, index) => index % 2 == 0)) bubbleProgress.Observe(species, line.Id);
        if (visualCheck)
        {
            if (args.Contains("--large-ui")) Settings["uiSize"] = "large";
            var lang = Argument(args, "language");
            if (lang is not null) Settings["language"] = SaveFile.NormalizeLanguage(lang);
        }
        if (measurementMode && args.Contains("--measure-frequent-drops"))
        {
            Settings["foodDropFrequency"] = "frequent";
            Settings["shinyDropFrequency"] = "frequent";
        }
        StampCompanions();
        icon = new Icon(iconStream);
        tray = new NotifyIcon { Icon = icon, Text = LocalReminderPreview.Enabled ? "Birdblob · 本地测试 / Local test" :
            measurementMode ? "Birdblob · 内存测试 / Memory test" :
            storage.SparrowPreview ? "Birdblob · 栗栗预览" : "Birdblob", Visible = true };
        tray.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) ShowTrayMenu(Cursor.Position); };
        tray.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left && !measurementMode) { ShowBirds(); ShowBirdhouse(); } };
        StartUpdateChecks();
        SystemEvents.DisplaySettingsChanged += MarkDisplayChanged;
        timer.Tick += (_, _) => Tick();
        RebuildWindows();
        returnPending = !measurementMode && motions.Count > 0 && !motions.Any(AwaitsFirstMeeting);
    }

    private JsonObject Settings => data["settings"]!.AsObject();
    private JsonArray Profiles => data["profiles"]!.AsArray();
    private bool CanInvite => Profiles.Count < SaveFile.MaxBirds;
    private JsonArray Collection => data["collection"]!.AsArray();
    private BirdSpriteWindow? Window(BirdMotion motion) => birds.Find(b => b.Motion == motion);
    private string Language => SaveFile.NormalizeLanguage(SaveFile.Read(Settings, "language", "zh-CN"));
    private string T(string zh, string en) => Language == "en" ? en : zh;
    // Older authored labels have a Traditional Chinese slot. It is never displayed.
    private string T(string zh, string _, string en) => T(zh, en);
    private static string? Argument(string[] args, string option) => args.Select(a => Program.Value(a, option)).FirstOrDefault(a => a is not null);

    private string DefaultBirdName(string species)
    {
        var name = ItemCatalog.Shared.Characters[species].Name;
        return T(name[0], name[1], name[2]);
    }
    private string BirdName(BirdMotion motion) => SaveFile.Read(motion.Profile, "nickname", "") is { Length: > 0 } name
        ? name : DefaultBirdName(motion.Species);

    private string SpeciesName(string species)
    {
        var c = ItemCatalog.Shared.Characters[species];
        return T(c.Zh, c.Tw, c.En);
    }

    private void MarkDisplayChanged(object? sender, EventArgs e) => displayChanged = true;
    private void ChangeDisplay(Screen screen)
    {
        var target = DisplayTarget.From(screen);
        if (target == display) return;
        foreach (var bird in birds) bird.Motion.PlaceForDisplayChange();
        var previous = display;
        display = target;
        RebuildWindows(previous);
    }

    private void AppendProfile(string species)
    {
        var profile = new JsonObject { ["id"] = "native-" + Guid.NewGuid().ToString("N"), ["species"] = species,
            ["roaming"] = "nearby", ["welcomePending"] = true, [CompanionCalendar.Joined] = CompanionCalendar.Key(Today()) };
        BirdOutfits.SetHat(profile, BirdOutfits.HatForInvite(data, species));
        Profiles.Add(profile);
        Settings["birds"]!.AsArray().Add(species);
    }

    private void Add(string species)
    {
        if (!CanInvite) return;
        AppendProfile(species);
        if (!Save())
        {
            Profiles.RemoveAt(Profiles.Count - 1); Settings["birds"]!.AsArray().RemoveAt(Profiles.Count);
            return;
        }
        AddWindow(Profiles.Count - 1);
        RefreshBirdhouse();
        ShowBirds();
    }

    private void Remove(BirdSpriteWindow bird)
    {
        var i = birds.IndexOf(bird);
        if (i < 0 || measurementMode) return;
        var species = Settings["birds"]!.AsArray();
        var oldProfile = Profiles[i]!.DeepClone();
        var oldSpecies = species[i]!.DeepClone();
        Profiles.RemoveAt(i); species.RemoveAt(i);
        if (!Save()) { Profiles.Insert(i, oldProfile); species.Insert(i, oldSpecies); RebuildWindows(); return; }
        items.Forget(bird.Motion, activeTime);
        StopPetChase(bird);
        birds.RemoveAt(i); motions.RemoveAt(i);
        StopVoice(bird);
        ambient.Forget(bird.Motion.Id);
        company.Forget(bird.Motion.Id);
        sparrowReplies.Remove(bird.Motion.Id);
        delayed.Remove(bird.Motion.Id); dialogueHistory.Remove(bird.Motion.Id); clickBursts.Remove(bird.Motion.Id);
        bird.Dispose();
        if (motions.Count == 0) { items.Reset(); ClearItemWindows(); company = new(); returnPending = false; }
        RefreshBirdhouse();
        UpdateTimer();
        Report();
    }

    private bool Save(bool report = true, JsonObject? snapshot = null)
    {
        try { storage.Write(snapshot ?? data); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (diagnostics is not null) throw;
            if (report) MessageBox.Show(T("保存失败：" , "儲存失敗：", "Could not save: ") + error.Message, "Birdblob");
            return false;
        }
        return true;
    }

    private bool ResetProgress(bool report = true)
    {
        var fresh = storage.Reset(Settings);
        foreach (var profile in fresh["profiles"]!.AsArray())
            CompanionCalendar.EnsureJoined(profile!.AsObject(), Today());
        try { storage.Write(fresh); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            if (report) MessageBox.Show(T("无法重置，原有进度已保留。\n", "無法重置，原有進度已保留。\n",
                "Could not reset. Your progress is unchanged.\n") + error.Message, "Birdblob", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        hidden = false;
        ApplyLoadedProgress(fresh);
        return true;
    }

    private void ApplyLoadedProgress(JsonObject loaded)
    {
        data = loaded;
        bubbleProgress = new(data);
        affectionAgainAt.Clear();
        recentUnlocks.Clear();
        DiscardBirdhouse();
        items.Reset();
        ambient.Clear();
        company = new();
        dialogueHistory.Clear(); clickBursts.Clear(); delayed.Clear(); sparrowReplies.Clear();
        clickReplies.Clear();
        motionDialogue.Clear(); lastAmbientSpeaker = null; previousBubbleFrequency = null;
        returnPending = false;
        userQuietUntil = activeTime;
        nextWelcomeCheck = activeTime + 1;
        welcomeQuietUntil = activeTime + 6;
        nextSave = activeTime + 10;
        RebuildWindows();
    }

    private void RebuildWindows(DisplayTarget? previous = null)
    {
        desktopMenu.Close();
        StopPetChase();
        pendingCalendar = null;
        rebuilding = true;
        try
        {
            StopAllVoices();
            sparrowReplies.Clear();
            motionDialogue.Clear();
            Dictionary<JsonObject, BirdMotion> parked = previous is null
                ? motions.Where(m => m.RoachBottomParked).ToDictionary(m => m.Profile)
                : [];
            foreach (var motion in motions)
            {
                company.Cancel(motion.Id);
                ResetClickBurst(motion);
                items.Interrupt(motion, activeTime, user: false);
            }
            ClearItemWindows();
            foreach (var bird in birds) bird.Dispose();
            birds.Clear(); motions.Clear();
            for (var i = 0; i < Profiles.Count; i++)
                AddWindow(i, parked.GetValueOrDefault(Profiles[i]!.AsObject()));
            items.Rebind(motions, previous, display);
        }
        finally { rebuilding = false; }
        RefreshBirdhouse();
        UpdateTimer();
        Report();
    }

    private void AddWindow(int index, BirdMotion? previouslyParked = null)
    {
        var profile = Profiles[index]!.AsObject();
        var scale = Math.Clamp(SaveFile.Read(Settings, "scale", 3), 2, 4);
        var motion = new BirdMotion(profile, display, scale, new((index + 1f) / (Profiles.Count + 1), 1), random,
            sprites.RoachFootprints);
        if (previouslyParked is not null) motion.RestoreRoachParking(previouslyParked);
        if (focusMode) motion.SetFocused(true, remember: false);
        ConfigureMotion(motion);
        var bird = new BirdSpriteWindow(motion, sprites, BirdName(motion),
            SaveFile.Read(Settings, "bubbles", true), SaveFile.Read(Settings, "alwaysOnTop", true), measurementMode,
            SaveFile.Read(Settings, "uiSize", "standard") == "large") { PetMode = petMode };
        bird.ActivatedBird += ClickBird;
        bird.DragStarted += b => { Interrupt(b); Speak(b.Motion, "drag"); Play(b, "flap"); };
        bird.PettedBird += PetInMode;
        bird.Motion.Sound += sound => Play(bird, sound);
        bird.Repositioned += b => { if (!rebuilding && !exiting) { Play(b, "flap"); Save(); } };
        bird.ContextRequested += ShowBirdMenu;
        bird.SpeechPresented += OnSpeechPresented;
        birds.Add(bird); motions.Add(motion);
        if (hidden) return;
        bird.Show();
        bird.Render(clock.Elapsed.TotalSeconds);
        if (diagnostics is not null) bird.SaveFrame(Path.Combine(diagnostics, $"bird-{index + 1}.png"));
    }

    private void Play(BirdSpriteWindow bird, string name)
    {
        if (hidden) return;
        if ((name is "call" or "dove-call-1" or "dove-coo-long") &&
            SaveFile.Read(Settings, "callNotes", true))
            bird.Note(clock.Elapsed.TotalSeconds);
        audio.Play(name == "hop_land" ? "step" : name, bird.Motion.Species, bird.Motion.Id, activeTime,
            SaveFile.Read(Settings, "muted", false) ? 0 : SaveFile.Read(Settings, "volume", .2), voiceRandom);
    }

    private void StopVoice(BirdSpriteWindow bird)
    {
        bird.ClearCallNote();
        audio.Cancel(bird.Motion.Id);
        if (cooBird != bird) return;
        coo = null; cooBird = null;
        if (bird.Motion.State == "coo") bird.Motion.Start("idle");
    }

    private void StopAllVoices()
    {
        if (cooBird is { } bird) StopVoice(bird);
        audio.Stop();
    }

    private void ClickBird(BirdSpriteWindow bird) => InteractClick(bird, realClick: true);

    private void InteractClick(BirdSpriteWindow bird, bool realClick, float? pointerX = null)
    {
        CancelStories();
        CancelTrick(bird);
        userQuietUntil = activeTime + 3;
        var motion = bird.Motion;
        if (motion.SparrowStartled)
        {
            if (realClick) return;
            Interrupt(bird);
        }
        var sleeping = motion.State == "sleep";
        if (sleeping || !realClick) ResetClickBurst(motion);
        if (realClick)
        {
            if (items.IsBusy(motion) || motion.State == "eat")
            {
                ResetClickBurst(motion);
                return;
            }
            if (!clickBursts.TryGetValue(motion.Id, out var taps)) clickBursts[motion.Id] = taps = new();
            switch (taps.Tap(activeTime))
            {
                case ClickReaction.Pet:
                    PetBird(bird, fromClickBurst: true);
                    return;
                case ClickReaction.Wait:
                    return;
                case ClickReaction.Reply:
                    if (SaveFile.Read(Settings, "bubbles", true)) clickReplies[motion.Id] = activeTime + 7;
                    return;
            }
        }
        var previous = !sleeping && cooBird == bird ? coo : null;
        items.Interrupt(bird.Motion, activeTime);
        company.Cancel(bird.Motion.Id);
        delayed.Remove(bird.Motion.Id);
        bird.ClearSpeech();
        if (!sleeping && bird.Motion.Species == "dove")
        {
            if (cooBird is { } old) StopVoice(old);
            cooBird = bird;
            coo = CooPhrase.Tap(activeTime, previous);
        }
        else { StopVoice(bird); Play(bird, "call"); }
        motion.LookToward(pointerX ?? Cursor.Position.X);
        motion.Start(sleeping ? "wake_up" : motion.Species == "heron" && random.NextDouble() < .5 ? "neck_extend" : "look_around", user: true);
        if (motion.State == "neck_extend") company.Begin(motion, 2, true);
        var key = sleeping ? (DateTime.Now.Hour is < 7 or >= 19 ? "night_wake" : "wake") : "click";
        if (motion.Species == "heron" && key == "click") delayed[motion.Id] = (activeTime + .3 + random.NextDouble() * .4, key);
        else Speak(motion, key);
    }

    private void PetBird(BirdSpriteWindow bird, bool fromClickBurst = false)
    {
        bird.FinishGesture(true);
        if (!fromClickBurst) ResetClickBurst(bird.Motion);
        var repeat = bird.Motion.State == "pet_happy";
        if (repeat && !fromClickBurst) StopVoice(bird); else Interrupt(bird, clearClicks: false);
        bird.Motion.Start("pet_happy", user: true);
        company.Begin(bird.Motion, 1, true);
        bird.Heart();
        if (fromClickBurst) Speak(bird.Motion, "pet");
        else if (!repeat)
        {
            var species = bird.Motion.Species;
            var first = bubbleProgress.Pending(species);
            if (!bubbleProgress.Affection(species) || (!first && (activeTime < affectionAgainAt.GetValueOrDefault(species) || itemRandom.NextDouble() >= .25)) ||
                !SpeakAffection(bird.Motion, first)) Speak(bird.Motion, "pet");
        }
    }

    private void PetInMode(BirdSpriteWindow bird, PetFeedback feedback)
    {
        if (feedback == PetFeedback.DelightSpeech)
        {
            Speak(bird.Motion, "scritches_content");
            return;
        }
        if (feedback == PetFeedback.Start)
        {
            StopPetChase();
            Interrupt(bird);
            petTarget = bird;
        }
        if (feedback == PetFeedback.Start || bird.Motion.State != "pet_happy") company.Begin(bird.Motion, 1, true);
        var playPetSound = feedback is PetFeedback.Delight or PetFeedback.TripleTap;
        if (playPetSound) audio.Cancel(bird.Motion.Id);
        bird.Motion.Scritches(playPetSound, longHold: feedback == PetFeedback.Delight);
        bird.Heart();
        if (feedback == PetFeedback.Start) Speak(bird.Motion, "scritches");
    }

    private void CallBird(BirdSpriteWindow bird, bool automatic = false)
    {
        if (bird.Motion.Dragging) return;
        bird.FinishGesture(true);
        if (!automatic) Interrupt(bird);
        else StopVoice(bird);
        if (bird.Motion.Species != "dove")
        {
            bird.Motion.Start("call", automatic, user: !automatic);
            if (!automatic && bird.Motion.State == "call") EntryDialogue(bird.Motion);
            return;
        }
        if (cooBird is { } other) StopVoice(other);
        cooBird = bird;
        coo = CooPhrase.Call(activeTime, automatic);
    }

    private void AdvanceVoices()
    {
        audio.Reap();
        if (cooBird is { } bird && coo is { } phrase && !bird.GestureInProgress &&
            phrase.Advance(activeTime, echo =>
                {
                    var key = echo ? "echo" : "coo";
                    if (phrase.Automatic) TryAmbientSpeech(bird.Motion, key, cooing: bird);
                    else Speak(bird.Motion, key);
                },
                longNote => { bird.Motion.Coo(longNote); Play(bird, longNote ? "dove-coo-long" : "dove-call-1"); }))
        {
            // Let the final sound finish naturally.
            cooBird = null; coo = null;
        }
        if (focusMode || activeTime < nextAmbient) return;
        nextAmbient = activeTime + .25;
        if (!SaveFile.Read(Settings, "autoCalls", true) || birds.Any(b => b.Motion.TrickInProgress)) return;
        var id = ambient.Advance(activeTime, birds.Select(b => b.Motion.Id), id =>
            coo is null && motions.Any(b => b.Id == id && CompanyAvailable(b)));
        if (id is not null) CallBird(birds.First(b => b.Motion.Id == id), automatic: true);
    }

    private void HideBirds()
    {
        desktopMenu.Close();
        hidden = true;
        caretProbe.Clear();
        if (petMode) SetPetMode(false);
        company.Hide();
        delayed.Clear();
        sparrowReplies.Clear();
        birdhouse?.Close();
        StopAllVoices();
        items.Hide();
        ClearItemWindows();
        foreach (var bird in birds)
        {
            bird.Motion.CancelPointerAvoidance();
            ResetClickBurst(bird.Motion);
            bird.Motion.CancelSparrowStartle();
            CancelTrick(bird);
            bird.Hide();
        }
        UpdateTimer();
        Report();
    }

    private void ShowBirds()
    {
        hidden = false;
        var now = clock.Elapsed.TotalSeconds;
        RenderItems(now);
        foreach (var bird in birds) bird.Show();
        RenderFlock(now);
        UpdateTimer();
        Report();
    }

    private void RenderFlock(double now, bool fullFrame = true)
    {
        var christmas = birds.Any(bird => bird.ChristmasGreetingAt(now));
        foreach (var bird in birds)
            if (fullFrame || bird.Motion.Dragging || bird.GreetingHat != christmas)
            {
                bird.GreetingHat = christmas;
                bird.Render(now);
            }
    }

    private void UpdateTimer()
    {
        last = clock.Elapsed.TotalSeconds;
        carry = 0;
        timer.Interval = !hidden && birds.Count > 0 ? 16 : 250;
        timer.Start();
    }

    private void Tick()
    {
        var now = clock.Elapsed.TotalSeconds;
        if (exitAfter > 0 && now >= exitAfter) { ExitThread(); return; }
        if (measurePanelCycling && measurementCycles < 20 && now >= nextMeasurementCycle)
        {
            if (birdhouse is not { Visible: true })
                ShowBirdhouse();
            else if (houseView!.CurrentPage == BirdhouseView.Page.Residents)
                houseView.ShowPage(BirdhouseView.Page.Bubbles);
            else
            {
                birdhouse.Close();
                measurementCycles++;
            }
            nextMeasurementCycle = now + 2;
        }
        if (!measurementPanelOpened && measurementPanel != "desktop")
        {
            measurementPanelOpened = true;
            if (measurementPanel == "settings") ShowSettings();
            else if (measurementPanel == "birdhouse") ShowBirdhouse();
            else OpenBirdhouse(collection: measurementPanel == "collection", bubbles: measurementPanel == "bubble-guide");
            if (exiting) return;
            now = clock.Elapsed.TotalSeconds;
        }
        if (displayChanged)
        {
            displayChanged = false;
            CancelFries();
            ChangeDisplay(Screen.AllScreens.FirstOrDefault(s => s.DeviceName == display.Name) ?? Screen.PrimaryScreen ?? Screen.AllScreens[0]);
        }
        if (!hidden && birds.Count > 0)
        {
            TrackFries();
            carry += Math.Clamp(now - last, 0, .1);
            var steps = Math.Min(3, (int)(carry * 30));
            carry -= steps / 30d;
            var food = focusMode ? DropFrequency.Off : AmbientDrops.Read(Settings, shiny: false);
            var shiny = focusMode ? DropFrequency.Off : AmbientDrops.Read(Settings, shiny: true);
            // Outside the bird, only read the pointer; never take capture for a chase.
            var avoidPointer = steps > 0 && PointerAvoidanceEnabled;
            var avoidCaret = steps > 0 && CaretAvoidanceEnabled;
            var pointer = steps > 0 && (petMode || avoidPointer) ? Cursor.Position : (Point?)null;
            var handPressed = (pointer.HasValue || avoidCaret) && Control.MouseButtons != MouseButtons.None;
            var caret = steps > 0 ? caretProbe.Poll(avoidCaret && !handPressed) : null;
            for (var i = 0; i < steps; i++)
            {
                activeTime += FrameStep;
                if (avoidPointer || avoidCaret || avoidanceWasEnabled)
                    AdvancePointerAvoidance(avoidPointer && !handPressed ? pointer : null, caret);
                avoidanceWasEnabled = avoidPointer || avoidCaret;
                foreach (var bird in birds) TickMotion(bird, caret);
                items.Advance(activeTime, FrameStep, motions, food, shiny);
                if (petMode) AdvancePetChase(pointer, FrameStep, handPressed);
            }
            if (steps > 0) { AdvanceVoices(); AdvanceCompany(steps * FrameStep); RenderItems(now); }
            RenderFlock(now, fullFrame: steps > 0);
            if (steps > 0 && birds.Any(b => b.Speaking))
            {
                occupiedSpeech.Clear();
                foreach (var bird in birds.OrderByDescending(b => b.SpeechPriority)) PresentDesktopSpeech(bird, now, caret);
            }
            else if (steps > 0)
            {
                occupiedSpeech.Clear();
                foreach (var bird in birds) bird.PresentSpeech(now, occupiedSpeech);
            }
        }
        last = now;
        if (now >= nextTrim) { nextTrim = now + 5; sprites.Trim(now); RefreshHouseDay(); }
        if (visualCheck && !visualCaptured && now >= 1.8)
        {
            visualCaptured = true;
            CaptureVisuals(now);
        }
        if (diagnostics is not null && now >= nextReport) { nextReport = now + 2; Report(); }
    }

    private void Report()
    {
        if (diagnostics is null) return;
        var payload = new
        {
            nativePreview = true, productionStorageAccess = false, pid = Environment.ProcessId, hidden, measurementMode,
            heartbeat = Stopwatch.GetTimestamp(), seconds = clock.Elapsed.TotalSeconds, loadedSheets = sprites.Count, scale = display.Dpi,
            items = items.Drops.Select(i => new { i.Id, i.Kind, i.Claimed, i.Ambient, i.Shiny, carrier = i.Carrier?.Id }),
            foodFrequency = AmbientDrops.Key(AmbientDrops.Read(Settings, shiny: false)),
            shinyFrequency = AmbientDrops.Key(AmbientDrops.Read(Settings, shiny: true)),
            automaticFoodDrops = items.AutomaticFoodDrops, automaticShinyDrops = items.AutomaticShinyDrops,
            giftCount = items.Gifts.Count, collectionCount = Collection.Count, collectionSlots = ItemCatalog.Shared.Treasures.Length,
            collectionVisible = treasurePanel?.Visible == true,
            panelCycles = measurementCycles, cyclingPanelOpen = measurePanelCycling && birdhouse?.Visible == true,
            panel = measurementPanel, panelVisible = measurementPanel switch
            {
                "settings" => settingsVisible && measurementForm?.Visible == true, "birdhouse" => birdhouse?.Visible == true,
                "collection" => treasurePanel?.Visible == true, "bubble-guide" => bubblePanel?.Visible == true, _ => true
            },
            birds = birds.Select(b => new
            {
                id = b.Motion.Id, species = b.Motion.Species, state = b.Motion.State,
                x = b.Motion.Position.X, y = b.Motion.Position.Y, b.Clicks, b.Drags, b.Cancellations, b.Presents, visible = b.Visible
            })
        };
        try
        {
            // A leading newline isolates a record left incomplete by an interrupted write.
            var record = Encoding.UTF8.GetBytes("\n" + JsonSerializer.Serialize(payload) + "\n");
            using var log = new FileStream(Path.Combine(diagnostics, "state.ndjson"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            log.Write(record);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Diagnostics are optional; the independent sampler rejects a missing or stale heartbeat.
        }
    }

    protected override void ExitThreadCore()
    {
        if (exiting) return;
        exiting = true;
        caretProbe.Dispose();
        StopUpdateChecks();
        desktopMenu.Dispose();
        timer.Stop();
        if (diagnostics is null) SaveCheckpoint();
        measurementForm?.Close();
        StopAllVoices();
        audio.Dispose();
        birdhouse?.Close();
        ClearItemWindows();
        SystemEvents.DisplaySettingsChanged -= MarkDisplayChanged;
        foreach (var bird in birds) bird.Dispose();
        birds.Clear();
        tray.Visible = false;
        tray.Dispose();
        icon.Dispose();
        iconStream.Dispose();
        timer.Dispose();
        sprites.Dispose();
        base.ExitThreadCore();
    }
}
