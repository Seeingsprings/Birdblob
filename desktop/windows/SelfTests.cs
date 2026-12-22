using System.Text.Json;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class SelfTests
{
    public static void Run(string output)
    {
        var checks = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new InvalidOperationException(label); checks++; }

        using var sprites = new Sprites();
        foreach (var clip in sprites.Definitions)
        {
            var image = sprites.Get(clip, 0);
            Check(image.Width >= clip.Width * clip.Frames && image.Height >= clip.Height, clip.Resource);
            Check(Sprites.Frame(clip, 100) < clip.Frames, clip.Resource + " frame");
        }
        foreach (var state in new[] { "idle", "walk", "fly", "coo", "pet_happy", ScritchPose.Key, BirdTricks.SixSeven })
        {
            var clip = sprites.Definition("dove", state);
            Check(clip.Key == state && clip.Resource == $"sheet/windows-dove/{state}.png" && clip.X == 48 && clip.Y == 86,
                "Dove uses the chick atlas at the same perch anchor for " + state);
        }
        sprites.Trim(31);
        Check(sprites.Count == 0, "Unused sheets unload.");
        var monitor = new DisplayTarget("test", new Rectangle(-1440, 0, 1440, 860), 1.5f);
        var syllables = new List<bool>();
        var coo = CooPhrase.Tap(0, null);
        coo = CooPhrase.Tap(.3, coo);
        coo = CooPhrase.Tap(.65, coo);
        var echo = false;
        Check(!coo.Advance(1.34, _ => { }, syllables.Add) && syllables.Count == 0, "Coo waits for the end of the tap sequence.");
        coo.Advance(1.36, value => echo = value, syllables.Add);
        coo.Advance(1.62, _ => { }, syllables.Add);
        Check(echo && syllables.SequenceEqual(new[] { false }), "Coo echoes the first interval after the tap window.");
        coo.Advance(1.67, _ => { }, syllables.Add);
        coo.Advance(2.02, _ => { }, syllables.Add);
        Check(syllables.SequenceEqual(new[] { false, false, true }), "The echo finishes with a long note.");
        Check(coo.Advance(3, _ => { }, syllables.Add) && syllables.Count == 3 && CooPhrase.Frame(.5, true) == 3,
            "The coo ends without repeating and holds its puff on a long note.");
        var ambient = new AmbientVoice(new(55));
        Check(ambient.Advance(0, ["a", "b"], _ => true) is null && ambient.Advance(89, ["a", "b"], _ => true) is null &&
            ambient.Advance(180, ["a", "b"], _ => true) == "a" && ambient.Advance(194, ["a", "b"], _ => true) is null &&
            ambient.Advance(195, ["a", "b"], _ => true) == "b", "Automatic calls observe active time and the global gap.");
        foreach (var species in SaveFile.Species)
        {
            var variations = Enumerable.Range(1, 3).Select(variant => BirdAudio.ReadSamples($"{species}-call-{variant}")).ToArray();
            Check(variations.All(samples => samples.First() == 0 && samples.Last() == 0 &&
                samples.Max(s => Math.Abs((int)s)) is > 500 and < 12_000) && variations.Select(samples => samples.Length).Distinct().Count() == 3,
                "Three soft, unclipped, distinct call variations are bundled for " + species);
            var hum = BirdAudio.CreatePetHum(species);
            Check(hum.Length is > 4410 and < 11_025 && hum[0] == 0 && hum[^1] == 0 &&
                hum.Max(s => Math.Abs((int)s)) is > 1000 and < 7500, "Petting has a short, soft hum for " + species);
            var voice = new BirdMotion(new() { ["species"] = species }, monitor, 3, new(.5f, .7f), new(55));
            var sounds = new List<string>();
            voice.Sound += sounds.Add;
            foreach (var action in new[] { "call", "pet_happy" })
            {
                voice.Start(action);
                for (var i = 0; i < 60; i++) voice.Tick(1 / 30d, false);
            }
            Check(sounds.SequenceEqual(new[] { "call", "pet" }) && voice.State == "idle", "Each interaction emits one sound and settles.");
            voice.Start("call");
            voice.Tick(.1, false);
            voice.Drag(voice.Position);
            voice.Tick(.1, false);
            Check(sounds.Count == 2, "Dragging interrupts an unplayed call.");
        }
        Check(BirdAudio.ReadSamples("dove-coo-long").Length > BirdAudio.ReadSamples("dove-call-1").Length &&
            BirdAudio.ReadSamples("pet").Length > 0, "Long dove coo and pet audio are available.");
        var heron = new BirdMotion(new() { ["species"] = "heron" }, monitor, 3, new(.5f, .7f), new(55));
        heron.Start("neck_super_extend");
        var neck = new List<string>();
        for (var i = 0; i < 240; i++)
        {
            if (neck.Count == 0 || neck[^1] != heron.State) neck.Add(heron.State);
            heron.Tick(1 / 30d, false);
        }
        Check(neck.SequenceEqual(new[] { "neck_super_extend", "neck_super_hold", "neck_super_retract", "idle" }),
            "Heron stretches, holds, retracts, and returns to idle.");
        foreach (var species in SaveFile.Species)
        foreach (var fps in new[] { 30, 60, 120 })
        foreach (var action in new[] { "walk", "hop", "fly" })
        {
            var motion = new BirdMotion(new() { ["species"] = species }, monitor, 3, new(.55f, .8f), new(55));
            motion.Start(action);
            var states = new HashSet<string>();
            for (var i = 0; i < fps * 12; i++)
            {
                states.Add(motion.State);
                motion.Tick(1d / fps, false);
                Check(monitor.Area.Contains(Point.Round(motion.Position)), "Negative-origin position inside target screen.");
                var clip = sprites.Definition(species, motion.State);
                Check(Sprites.Frame(clip, motion.Elapsed) < clip.Frames, "Motion references a valid animation frame.");
            }
            Check(motion.State == "idle" && states.Contains(action), action + " completes.");
            motion.Drag(new(-3000, -70)); motion.Release();
            for (int i = 0; i < fps; i++) motion.Tick(1d / fps, false);
            Check(motion.State == "idle" && SaveFile.Point(motion.Profile, "perch") is { X: >= 0, Y: >= 0 }, "Drag lands and stores normalized coordinates.");
        }

        var storage = new SaveFile(Path.Combine(output, "self-test-profile-" + Guid.NewGuid().ToString("N")));
        var sample = SaveFile.Parse("""
            {"version":2,"settings":{"birds":["dove","gull","dove","dove"],"language":"en","nicknames":{"dove":"Dot"},"scale":4},
             "collection":[{"kind":"button","count":7,"discoveredAt":"2026-01-01T00:00:00.000Z"}],
             "profiles":[{"id":"old-dove","species":"dove","perch":{"x":0.2,"y":0.5},"anchor":{"x":0.24,"y":0.52},"roaming":"nearby"},
             null, {"nickname":"Speck"}]}
            """);
        storage.Write(sample);
        var loaded = storage.Load();
        Check(loaded["profiles"]![0]!["id"]!.GetValue<string>() == "old-dove", "ID survives round trip.");
        Check(Math.Abs(SaveFile.Point(loaded["profiles"]![0]!.AsObject(), "perch")!.Value.X - .2f) < .001f, "Perch survives round trip.");
        Check(loaded["settings"]!["nicknames"] is null &&
            loaded["profiles"]!.AsArray().Select(p => SaveFile.Read(p, "nickname", "")).SequenceEqual(["Dot", "", "Speck", "Dot"]),
            "Legacy nicknames move to each existing profile without overwriting an individual nickname.");
        Check(loaded["collection"]![0]!["count"]!.GetValue<int>() == 7, "Collection survives round trip.");
        Check(loaded["settings"]!["language"]!.GetValue<string>() == "en", "Settings survive round trip.");
        File.WriteAllText(storage.Pathname, """
            {"version":2,"settings":{"birds":["crow"],"weatherGreetings":true,
             "weatherCity":{"name":"Sample City","latitude":40.1,"longitude":-74.3},"calendarGreetingCategories":["western-holidays"]},
             "profiles":[{"nickname":"Dot"}],"collection":[],"bubbleGuide":{"crow":{"heard":["crow/first_meeting/1"]}},
             "contextGreetingDates":{"weather":"2026-12-05","calendar":"2026-12-05","late-night":"2026-12-04"}}
            """);
        var upgraded = storage.Load();
        storage.Write(upgraded);
        var persisted = JsonNode.Parse(File.ReadAllText(storage.Pathname))!;
        Check(persisted["settings"]!["weatherGreetings"] is null && persisted["settings"]!["weatherCity"] is null &&
            persisted["contextGreetingDates"]!["weather"] is null, "Saving an older profile drops retired weather settings and history.");
        Check(SaveFile.Read(persisted["contextGreetingDates"], "calendar", "") == "2026-12-05" &&
            SaveFile.Read(persisted["contextGreetingDates"], "late-night", "") == "2026-12-04" &&
            ContextGreetings.ReadCategories(persisted["settings"]!.AsObject()) == CalendarGreetingCategories.WesternHolidays &&
            SaveFile.Read(persisted["profiles"]![0], "nickname", "") == "Dot" &&
            persisted["bubbleGuide"]!["crow"]!["heard"]![0]!.GetValue<string>() == "crow/first_meeting/1",
            "Retiring weather preserves greetings, the bubble guide, and the bird's nickname.");
        var empty = SaveFile.Parse("""{"version":2,"settings":{"birds":[]},"collection":[]}""");
        storage.Write(empty);
        Check(storage.Load()["profiles"]!.AsArray().Count == 0, "Intentionally empty population stays empty.");
        try { storage.Write(SaveFile.Parse("""{"version":2,"settings":{"birds":["owl"]},"collection":[]}""")); }
        catch (InvalidDataException) { checks++; }
        Check(storage.Load()["profiles"]!.AsArray().Count == 0, "Invalid data did not replace the save.");
        FlockLimitUpgradeTests.Run(output, Check);
        ItemTests.Run(Check, sprites);
        BubbleTests.Run(Check);
        PortableUpdateTests.Run(Check);
        PreviewContext.TestUpdateNotices(output, Check);
        PreviewContext.TestReminderPreview(output, Check);
        PreviewContext.TestFallPreviewPhysics(Check);
        WindowsStartupTests.Run(output, Check);
        FullTests.Run(output, Check);
        PreviewContext.TestPanels(output, Check);
        PreviewContext.TestOutfits(output, sprites, Check);
        PreviewContext.TestOutfitInvitations(output, Check);
        PreviewContext.TestChristmasOutfits(output, Check);
        PreviewContext.TestCompanion(output, Check);
        PreviewContext.TestSparrow(output, Check);
        PreviewContext.TestCallNotes(output, Check);
        PreviewContext.TestPlayfulActions(output, Check);
        PreviewContext.TestCompanionPolish(output, Check);
        PreviewContext.TestShineStory(output, Check);
        PreviewContext.TestContextGreetings(output, Check);
        PreviewContext.TestPointerAvoidance(output, Check);
        PreviewContext.TestNightmareMorning(output, Check);
        File.WriteAllText(Path.Combine(output, "self-test-results.json"), JsonSerializer.Serialize(new { passed = true, checks }));
    }
}
