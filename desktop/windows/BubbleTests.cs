using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class BubbleTests
{
    public static void Run(Action<bool, string> check)
    {
        var catalog = ItemCatalog.Shared;
        var data = SaveFile.Defaults();
        var progress = new BubbleProgress(data);
        var random = new Random(20);
        foreach (var species in SaveFile.Species)
        {
            var entries = catalog.BubbleEntries(species);
            check(entries.Count > 35 && !entries.Any(e => string.IsNullOrEmpty(catalog.Hint("en", e))) &&
                entries.All(e => e.Text.Length == 3 && e.Text.Distinct().Count() >= 2), "Each catalogue is translated and has a visible trigger hint.");
            check(entries.Select(e => e.Id).Distinct().Count() == entries.Count &&
                entries.Select(e => string.Join('\n', e.Text)).Distinct().Count() == entries.Count, "Variants have stable distinct identities and no duplicate lines.");
            check(entries.All(e => !e.Id.Contains("/pair/", StringComparison.Ordinal) && !e.Hint.StartsWith("pair_", StringComparison.Ordinal)),
                "Removed chat lines are not included in any species’ guide.");
            check(progress.Count(species) == 0 && !progress.Affection(species), "Importing an older save starts a new guide.");
            foreach (var reaction in new[] { "scritches", "scritches_content", "pet_request" })
            {
                var variants = entries.Where(e => e.Hint == reaction).ToArray();
                check(variants.Select(e => e.Id).SequenceEqual(Enumerable.Range(1, 3).Select(i => $"{species}/{reaction}/{i}")) &&
                    variants.All(e => catalog.Line("zh-CN", species, reaction, random, heard: id => id != e.Id)?.Text == e.Text[0] &&
                        catalog.ReplayLine("en", species, e.Id)?.Text == e.Text[2]),
                    $"{species}/{reaction} has three reachable, bilingual guide lines with stable IDs.");
            }
            foreach (var reaction in new[] { "pet", "repeat" })
            {
                var prefix = $"{species}/{reaction}/";
                var line = catalog.Line("zh-CN", species, reaction, random, heard: id => id.StartsWith(prefix, StringComparison.Ordinal));
                check(line?.Id.StartsWith(prefix, StringComparison.Ordinal) == true,
                    $"{species}/{reaction} uses contextual lines even when they have all been heard.");
            }
            foreach (var scene in new[] { "midday", "return_visit", "pet", "caret_yield", "food", "repeat" })
            foreach (var tone in new[] { "kind", "joke" })
            {
                var id = $"{species}/{scene}/{tone}";
                var zh = catalog.Line("zh-CN", species, scene, random, heard: old => old != id);
                var en = catalog.ReplayLine("en", species, id);
                check(zh?.Id == id && !string.IsNullOrWhiteSpace(zh.Text) &&
                    en?.Id == id && !string.IsNullOrWhiteSpace(en.Text) && zh.Text != en.Text,
                    $"{id} is reachable and has one identity in both languages.");
            }
        }

        var sparrow = catalog.BubbleEntries("sparrow");
        const string backwardsHello = "sparrow/peek_return/3";
        check(sparrow.Count == 125 && sparrow.Count(e => e.Hint == "reflection") == 16 &&
            catalog.ReplayLine("zh-CN", "sparrow", backwardsHello)?.Text == "刚才那下是倒着打招呼。" &&
            catalog.Line("en", "sparrow", "peek_return", random, heard: id => id != backwardsHello)?.Id == backwardsHello,
            "The sparrow guide keeps its original reflections and return joke and adds three translated lines.");

        foreach (var (species, trigger, id) in new[] {
            ("crow", "morning", "crow/morning/4"), ("gull", "midday", "gull/midday/3"),
            ("dove", "evening", "dove/evening/4"), ("crow", "return_visit", "crow/return_visit/3"),
            ("heron", "care_stretch", "heron/care_stretch/5"), ("crow", "idle", "crow/idle/17"),
            ("heron", "idle", "heron/idle/19"), ("gull", "idle", "gull/idle/22"), ("dove", "idle", "dove/idle/25")
        })
            check(catalog.Line("zh-CN", species, trigger, random, heard: heard => heard != id)?.Id == id,
                $"The new line for {species}/{trigger} is reachable through its guide trigger.");
        check(catalog.Line("zh-CN", "gull", "fish", random, heard: id => id != "gull/idle/5")?.Id != "gull/idle/5",
            "Sheltering the player from the wind is an idle line, not a reaction to finding a fish.");
        foreach (var (bird, trigger, text) in new[] {
            ("heron", "neck", "其它鸟做得到吗？"), ("heron", "stare", "没能成为人"),
            ("gull", "fries_pickup", "麦当劳薯条，条条条～"),
            ("crow", "idle", "请不要再叫我治病了。是的，你认错人了，我不是什么瘟疫先生。"),
            ("sparrow", "idle", "在？看看鸟"), ("sparrow", "fly", "虽然飞得慢，但我一直在飞啊。")
        })
        {
            var entry = catalog.BubbleEntries(bird).Single(e => e.Text[0] == text);
            check(entry.Hint == trigger && catalog.Line("zh-CN", bird, trigger, random, heard: id => id != entry.Id)?.Id == entry.Id,
                $"The added {bird}/{trigger} line is reachable through its action.");
        }

        var scuttle = catalog.BubbleEntries("heron").Where(entry => entry.Hint == "roach_start").ToArray();
        check(scuttle.Select(entry => entry.Id).SequenceEqual(new[] { "heron/roach_start/1", "heron/roach_start/2", "heron/roach_start/3" }) &&
            scuttle.All(entry => entry.Group == "habits" && catalog.ReplayLine("en", "heron", entry.Id)?.Text == entry.Text[2] &&
                catalog.Line("zh-CN", "heron", "roach_start", random, heard: id => id != entry.Id)?.Text == entry.Text[0]),
            "Cockroach keeps its original guide ID, adds two localized lines and can speak each through the corner dash.");

        var first = catalog.Line("zh-CN", "crow", "click", random)!;
        check(progress.Observe("crow", first.Id) && !progress.Observe("crow", first.Id) && !progress.Observe("heron", first.Id),
            "The same bubble is counted once and cannot be added to another species.");
        var pick = catalog.Line("en", "crow", "click", random, heard: progress.Heard)!;
        check(pick.Id != first.Id && pick.Text != first.Text, "A recurring trigger prefers unheard variants across languages.");
        foreach (var entry in catalog.BubbleEntries("crow")) progress.Observe("crow", entry.Id);
        var reloaded = new BubbleProgress(SaveFile.Parse(data.ToJsonString()));
        check(reloaded.Pending("crow") && reloaded.Heard("crow", first.Id) && reloaded.Count("heron") == 0,
            "Completion survives restart without affecting other species; celebration is still pending.");
        check(progress.Celebrate("crow") && !progress.Celebrate("crow"), "Celebration can only be acknowledged once.");
        var later = SaveFile.Parse(data.ToJsonString());
        // An older save may include retired chat lines and lack current solo lines.
        var seen = later["bubbleGuide"]!["crow"]!["heard"]!.AsArray();
        const string oldChat = "crow/pair/1/1";
        seen.RemoveAt(0); seen.Add(JsonValue.Create(oldChat));
        string[] oldWater = ["heron/care_water/4", "heron/care_water/5"];
        later["bubbleGuide"]!["heron"] = new JsonObject
        {
            ["heard"] = new JsonArray("heron/care_water/3", "heron/care_stretch/4", "heron/roach_start/1", "heron/scritches/1", "heron/pet_request/1", oldWater[0], oldWater[1]),
            ["affection"] = true, ["celebrated"] = true
        };
        var updated = new BubbleProgress(later);
        check(updated.Affection("crow") && !updated.Pending("crow") && updated.Count("crow") == catalog.BubbleEntries("crow").Count - 1 &&
            !updated.Heard("crow", oldChat) && catalog.ReplayLine("en", "crow", oldChat) is null,
            "Earned affection survives while old chat lines no longer count or replay.");
        check(updated.Affection("heron") && !updated.Pending("heron") && updated.Count("heron") == 5 &&
            updated.Heard("heron", "heron/care_water/3") && updated.Heard("heron", "heron/care_stretch/4") &&
            updated.Heard("heron", "heron/scritches/1") && updated.Heard("heron", "heron/pet_request/1") &&
            !updated.Heard("heron", "heron/scritches_content/1") &&
            updated.Heard("heron", "heron/roach_start/1") && !updated.Heard("heron", "heron/roach_start/2") &&
            !updated.Heard("heron", "heron/care_stretch/5") && oldWater.All(id => catalog.ReplayLine("zh-CN", "heron", id) is null),
            "An older save keeps the heard state on revised lines, ignores removed reminders and leaves new lines unheard.");
    }
}
