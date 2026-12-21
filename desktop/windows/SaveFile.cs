using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Birdblob.Windows;

internal sealed class SaveFile(string directory, bool sparrowPreview = false, bool writeEnabled = true)
{
    internal bool SparrowPreview => sparrowPreview;
    public static readonly string[] Species = ["crow", "heron", "gull", "dove", "sparrow"];
    public const int NicknameMaxLength = 16;
    internal const int MaxBirds = 6;
    private const int Rc20MaxBirds = 10;
    private const int MaximumBytes = 1024 * 1024;
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true };
    public string Pathname => Path.Combine(directory, "birdblob-preview.v2.json");

    public static JsonObject Defaults(bool sparrowPreview = false) => Parse(sparrowPreview ? """
        {"version":2,"settings":{"birds":["crow","heron","sparrow"],"scale":3,"language":"zh-CN","bubbles":true,"alwaysOnTop":true},
         "profiles":[{"welcomePending":true},{"welcomePending":true},{"welcomePending":true}],"collection":[]}
        """ : """
        {"version":2,"settings":{"birds":["crow","heron"],"scale":3,"language":"zh-CN","bubbles":true,"alwaysOnTop":true},
         "profiles":[{"welcomePending":true},{"welcomePending":true}],"collection":[]}
        """);

    public static JsonObject FreshProgress(JsonObject currentSettings, bool sparrowPreview = false)
    {
        var fresh = Defaults(sparrowPreview);
        var preferences = fresh["settings"]!.AsObject();
        foreach (var (key, value) in currentSettings)
            if (key is not ("birds" or "nicknames" or "collectionOrder")) preferences[key] = value?.DeepClone();
        return fresh;
    }

    public static JsonObject Parse(string json) => Parse(json, MaxBirds);

    private static JsonObject Parse(string json, int maxBirds)
    {
        if (JsonNode.Parse(json) is not JsonObject value ||
            value["version"]?.GetValue<int>() is not 2 ||
            value["settings"] is not JsonObject settings || settings["birds"] is not JsonArray birds ||
            birds.Count > maxBirds || birds.Any(b => !Species.Contains(b?.GetValue<string>())) ||
            value["collection"] is not JsonArray)
            throw new InvalidDataException($"Expected a Birdblob v2 save with up to {maxBirds} known birds.");
        if (value["profiles"] is { } existing && existing is not JsonArray)
            throw new InvalidDataException("The profiles field must be an array.");
        var source = value["profiles"] as JsonArray;
        var profiles = new JsonArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < birds.Count; i++)
        {
            if (source is not null && source.Count > i && source[i] is not null && source[i] is not JsonObject)
                throw new InvalidDataException("Invalid bird profile.");
            var old = source is not null && source.Count > i ? source[i] as JsonObject : null;
            var profile = old?.DeepClone().AsObject() ?? new JsonObject();
            var id = Read(profile, "id", "");
            if (!Regex.IsMatch(id, @"^[A-Za-z0-9_-]{1,80}$") || !ids.Add(id))
            {
                id = $"saved-bird-{i + 1}";
                while (!ids.Add(id)) id += "-copy";
            }
            profile["id"] = id;
            var species = birds[i]!.GetValue<string>();
            profile["species"] = species;
            var nickname = CleanNickname(profile.ContainsKey("nickname")
                ? Read(profile, "nickname", "") : Read(settings["nicknames"], species, ""));
            if (nickname.Length == 0) profile.Remove("nickname");
            else profile["nickname"] = nickname;
            if (!BirdOutfits.WearsHat(profile)) profile.Remove(BirdOutfits.Field);
            var roaming = Read(profile, "roaming", "nearby");
            profile["roaming"] = roaming is "bottom" or "nearby" or "desktop" ? roaming : "nearby";
            foreach (var key in new[] { "perch", "anchor" })
            {
                var point = Point(profile, key);
                if (point is { } p) SetPoint(profile, key, p);
                else profile.Remove(key);
            }
            profiles.Add(profile);
        }
        value["profiles"] = profiles;
        BirdOutfits.NormalizeInvites(value);
        settings.Remove("nicknames");
        // Older previews saved the selected city's coordinates and the last weather greeting.
        settings.Remove("weatherGreetings");
        settings.Remove("weatherCity");
        if (value["contextGreetingDates"] is JsonObject dates) dates.Remove("weather");
        settings["language"] = NormalizeLanguage(Read(settings, "language", "zh-CN"));
        ContextGreetings.MigrateSettings(settings);
        return value;
    }

    internal static string NormalizeLanguage(string language) => language == "en" ? "en" : "zh-CN";

    public static string CleanNickname(string value)
    {
        value = value.Trim();
        return value[..Math.Min(value.Length, NicknameMaxLength)];
    }

    public static T Read<T>(JsonNode? parent, string key, T fallback) =>
        parent is JsonObject obj && obj[key] is JsonValue found && found.TryGetValue<T>(out var v) ? v : fallback;

    public static PointF? Point(JsonObject profile, string key)
    {
        var p = profile[key];
        var x = Read(p, "x", float.NaN);
        var y = Read(p, "y", float.NaN);
        return float.IsFinite(x) && float.IsFinite(y) ? new(Math.Clamp(x, 0, 1), Math.Clamp(y, 0, 1)) : null;
    }

    public static void SetPoint(JsonObject profile, string key, PointF point) =>
        profile[key] = new JsonObject { ["x"] = point.X, ["y"] = point.Y };

    private static byte[] ReadSnapshot(string filename)
    {
        using var stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > MaximumBytes) throw new InvalidDataException("Save file is larger than 1 MB.");
        var bytes = new byte[(int)stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static JsonObject ParseSnapshot(byte[] bytes, int maxBirds)
    {
        using var reader = new StreamReader(new MemoryStream(bytes, writable: false), new UTF8Encoding(false, true));
        return Parse(reader.ReadToEnd(), maxBirds);
    }

    public JsonObject Load() => File.Exists(Pathname) ? ParseSnapshot(ReadSnapshot(Pathname), MaxBirds) : NewProfile();

    internal JsonObject? LoadForStartup(Func<JsonObject, int[]?> chooseResidents)
    {
        if (!File.Exists(Pathname)) return NewProfile();
        var original = ReadSnapshot(Pathname);
        var data = ParseSnapshot(original, Rc20MaxBirds);
        var profiles = data["profiles"]!.AsArray();
        if (profiles.Count <= MaxBirds) return data;

        var selected = chooseResidents(data);
        if (selected is null) return null;
        if (selected.Length != MaxBirds || selected.Distinct().Count() != MaxBirds ||
            selected.Any(index => index < 0 || index >= profiles.Count))
            throw new InvalidDataException($"Choose exactly {MaxBirds} different birds.");

        var kept = selected.Order().Select(index => profiles[index]!.DeepClone()).ToArray();
        data["profiles"] = new JsonArray(kept);
        var settings = data["settings"]!.AsObject();
        settings["birds"] = new JsonArray(kept.Select(profile => JsonValue.Create(Read(profile, "species", ""))).ToArray());
        var upgraded = JsonSerializer.SerializeToUtf8Bytes(data, Format);
        var english = Read(settings, "language", "zh-CN") == "en";
        var backup = Path.Combine(directory, $"birdblob-preview.v2.before-six-birds-{Guid.NewGuid():N}.json");
        try
        {
            if (!ReadSnapshot(Pathname).AsSpan().SequenceEqual(original))
                throw new IOException(english ? "The save changed while you were choosing birds." : "选择小鸟时，存档已被其他程序更改。");
            AtomicWrite(backup, path => WriteDurable(path, original), overwrite: false);
            AtomicWrite(Pathname, path => WriteDurable(path, upgraded));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            var message = english
                ? "Could not complete the birdhouse upgrade. The app did not replace your original save."
                : "鸟舍升级未完成。应用没有替换原存档。";
            throw new IOException($"{message}{Environment.NewLine}{error.Message}", error);
        }
        return data;
    }

    private JsonObject NewProfile()
    {
        var fresh = Defaults(sparrowPreview);
        fresh["introTipPending"] = true;
        return fresh;
    }
    public JsonObject Reset(JsonObject settings) => FreshProgress(settings, sparrowPreview);

    private static void WriteDurable(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    private static void AtomicWrite(string destination, Action<string> write, bool overwrite = true)
    {
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            write(temporary);
            File.Move(temporary, destination, overwrite);
        }
        finally { File.Delete(temporary); }
    }

    public void Write(JsonObject data)
    {
        if (!writeEnabled) throw new IOException("The portable update is still starting.");
        Directory.CreateDirectory(directory);
        AtomicWrite(Pathname, path => File.WriteAllText(path, data.ToJsonString(Format)));
    }

    internal void AllowWrites() => writeEnabled = true;
}
