using System.Text;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class FlockLimitUpgradeTests
{
    private const string BackupPattern = "birdblob-preview.v2.before-six-birds-*.json";

    internal static void Run(string output, Action<bool, string> check)
    {
        var root = Path.Combine(output, "flock-upgrade-" + Guid.NewGuid().ToString("N"));
        var six = Create("six", 6);
        var sixBefore = File.ReadAllBytes(six.Pathname);
        check(six.LoadForStartup(NoDialog)!["profiles"]!.AsArray().Count == 6 &&
            File.ReadAllBytes(six.Pathname).SequenceEqual(sixBefore) && Backups(six).Length == 0,
            "A six-bird save starts without migration or a write.");

        var cancelled = Create("cancelled", 10);
        var cancelledBefore = File.ReadAllBytes(cancelled.Pathname);
        check(cancelled.LoadForStartup(_ => null) is null && File.ReadAllBytes(cancelled.Pathname).SequenceEqual(cancelledBefore) &&
            Backups(cancelled).Length == 0, "Cancelling the upgrade leaves the original bytes untouched.");

        TestDialog(cancelled, output, check);
        foreach (var count in new[] { 7, 10 })
        {
            var store = Create($"upgrade-{count}", count);
            check(Throws<InvalidDataException>(() => store.Load()), "Only startup migration can read an oversized flock.");
            var original = File.ReadAllBytes(store.Pathname);
            int[] chosen = [count - 1, 1, 0, 5, 3, 2];
            var upgraded = store.LoadForStartup(data =>
            {
                check(data["profiles"]!.AsArray().Count == count, "The player can choose from every bird in the old save.");
                return chosen;
            });
            var expected = chosen.Order().ToArray();
            var reloaded = store.LoadForStartup(NoDialog)!;
            var reloadedProfiles = reloaded["profiles"]!.AsArray();
            check(reloadedProfiles.Select(p => SaveFile.Read(p, "id", "")).SequenceEqual(expected.Select(i => $"old-{i + 1}")) &&
                reloadedProfiles.Select(p => SaveFile.Read(p, "nickname", "")).SequenceEqual(expected.Select(i => $"Name {i + 1}")) &&
                reloadedProfiles.Select(p => SaveFile.Read(p, CompanionCalendar.Joined, "")).SequenceEqual(expected.Select(i => $"2026-09-{i + 1:00}")),
                "The upgrade preserves the chosen birds, original order, nicknames and companion dates across a restart.");
            check(reloaded["settings"]!["birds"]!.AsArray().Select(x => x!.GetValue<string>())
                    .SequenceEqual(expected.Select(i => SaveFile.Species[i % SaveFile.Species.Length])) &&
                JsonNode.DeepEquals(reloaded, upgraded), "Both population arrays remain aligned.");
            var backup = Backups(store).Single();
            var old = JsonNode.Parse(File.ReadAllText(backup))!;
            check(File.ReadAllBytes(backup).SequenceEqual(original) && old["profiles"]!.AsArray().Count == count,
                "The backup is a byte-for-byte readable copy with all original birds.");
            var guides = new BubbleProgress(reloaded);
            check(guides.Heard("crow", "crow/first_meeting/1") && guides.Affection("crow") &&
                JsonNode.DeepEquals(old["collection"], reloaded["collection"]) &&
                SaveFile.Read(reloaded["settings"], "scale", 0) == 4 && SaveFile.Read(reloaded["settings"], "muted", false),
                "Migration preserves the bubble guide, affinity, collection and settings.");
        }

        var locked = Create("locked-original", 7);
        var lockedBefore = File.ReadAllBytes(locked.Pathname);
        FileStream? lockHandle = null;
        try
        {
            check(Throws<IOException>(() => locked.LoadForStartup(_ =>
            {
                // On Windows this share mode permits snapshot reads but prevents replacing the original.
                lockHandle = new FileStream(locked.Pathname, FileMode.Open, FileAccess.Read, FileShare.Read);
                return [0, 1, 2, 3, 4, 5];
            })), "A locked save causes the atomic replacement to fail.");
        }
        finally { lockHandle?.Dispose(); }
        check(File.ReadAllBytes(locked.Pathname).SequenceEqual(lockedBefore) &&
            File.ReadAllBytes(Backups(locked).Single()).SequenceEqual(lockedBefore) &&
            Directory.GetFiles(Path.GetDirectoryName(locked.Pathname)!, "*.tmp").Length == 0,
            "A failed replace leaves both the original and completed backup intact and removes temporary files.");

        var invalid = Create("too-many", 11);
        check(Throws<InvalidDataException>(() => invalid.LoadForStartup(NoDialog)) && Backups(invalid).Length == 0,
            "A save above the old rc.20 limit is rejected without offering a migration.");
        check(Throws<InvalidDataException>(() => cancelled.LoadForStartup(_ => [0, 0, 1, 2, 3, 4])) &&
            File.ReadAllBytes(cancelled.Pathname).SequenceEqual(cancelledBefore) && Backups(cancelled).Length == 0,
            "Duplicate choices cannot write an incomplete flock.");

        SaveFile Create(string name, int count)
        {
            var directory = Path.Combine(root, name);
            Directory.CreateDirectory(directory);
            var store = new SaveFile(directory);
            var data = SaveFile.Defaults();
            var settings = data["settings"]!.AsObject();
            settings["language"] = "en";
            settings["scale"] = 4;
            settings["muted"] = true;
            settings["birds"] = new JsonArray(Enumerable.Range(0, count).Select(i =>
                JsonValue.Create(SaveFile.Species[i % SaveFile.Species.Length])).ToArray());
            data["profiles"] = new JsonArray(Enumerable.Range(0, count).Select(i => new JsonObject
            {
                ["id"] = $"old-{i + 1}", ["nickname"] = $"Name {i + 1}", [CompanionCalendar.Joined] = $"2026-09-{i + 1:00}"
            }).ToArray());
            data["bubbleGuide"] = JsonNode.Parse("""{"crow":{"heard":["crow/first_meeting/1"],"affection":true}}""");
            data["collection"] = JsonNode.Parse("""[{"kind":"button","count":7,"discoveredAt":"2026-09-01T00:00:00.000Z"}]""");
            File.WriteAllText(store.Pathname, data.ToJsonString() + Environment.NewLine, new UTF8Encoding(true));
            return store;
        }
    }

    private static void TestDialog(SaveFile store, string output, Action<bool, string> check)
    {
        store.LoadForStartup(data =>
        {
            var (dialog, list) = FlockLimitUpgradeDialog.Create(data);
            using (dialog)
            {
                dialog.Opacity = 0;
                dialog.Show();
                Application.DoEvents();
                var button = (Button)dialog.AcceptButton!;
                check(list.Items.Count == 10 && list.CheckedItems.Count == 0 && !button.Enabled &&
                    list.Items[0]!.ToString()!.StartsWith("1. Name 1 · ") && list.Items[5]!.ToString()!.StartsWith("6. Name 6 · "),
                    "The chooser lists distinct nicknames for same-species birds and starts with nothing selected.");
                for (var i = 0; i < 5; i++) list.SetItemChecked(i, true);
                check(!button.Enabled, "Five selections cannot start the migration.");
                list.SetItemChecked(9, true);
                list.SetItemChecked(8, true);
                check(button.Enabled && list.CheckedItems.Count == 6 && !list.GetItemChecked(8),
                    "Six birds can be confirmed and a seventh selection is prevented.");
                using var screenshot = new Bitmap(dialog.ClientSize.Width, dialog.ClientSize.Height);
                dialog.Controls[0].DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
                screenshot.Save(Path.Combine(output, "six-bird-upgrade.png"));
                list.SetItemChecked(0, false);
                check(!button.Enabled, "Unchecking a bird disables confirmation again.");
                dialog.Close();
            }
            return null;
        });
    }

    private static string[] Backups(SaveFile save) => Directory.GetFiles(Path.GetDirectoryName(save.Pathname)!, BackupPattern);
    private static int[]? NoDialog(JsonObject _) => throw new InvalidOperationException("Unexpected migration dialog.");

    private static bool Throws<T>(Action execute) where T : Exception
    {
        try { execute(); return false; }
        catch (T) { return true; }
    }
}
