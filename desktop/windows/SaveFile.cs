using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Birdblob.Windows;

internal sealed class SaveFile(string directory, bool sparrowPreview = false)
{
    internal bool SparrowPreview => sparrowPreview;
    public static readonly string[] Species = ["crow", "heron", "gull", "dove", "sparrow"];
    public const int NicknameMaxLength = 16;
    internal const int MaxBirds = 10;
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

    public static JsonObject Parse(string json)
    {
        if (JsonNode.Parse(json) is not JsonObject value ||
            value["version"]?.GetValue<int>() is not 2 ||
            value["settings"] is not JsonObject settings || settings["birds"] is not JsonArray birds ||
            birds.Count > MaxBirds || birds.Any(b => !Species.Contains(b?.GetValue<string>())) ||
            value["collection"] is not JsonArray)
            throw new InvalidDataException($"Expected a Birdblob v2 save with up to {MaxBirds} known birds.");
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

    private static JsonObject ReadFrom(string filename)
    {
        using var stream = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > MaximumBytes) throw new InvalidDataException("Save file is larger than 1 MB.");
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true));
        return Parse(reader.ReadToEnd());
    }

    public JsonObject Load()
    {
        if (File.Exists(Pathname)) return ReadFrom(Pathname);
        var fresh = Defaults(sparrowPreview);
        fresh["introTipPending"] = true;
        return fresh;
    }
    public JsonObject Reset(JsonObject settings) => FreshProgress(settings, sparrowPreview);

    private static void AtomicWrite(string destination, string contents)
    {
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, contents);
            File.Move(temporary, destination, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public void Write(JsonObject data)
    {
        Directory.CreateDirectory(directory);
        AtomicWrite(Pathname, data.ToJsonString(Format));
    }
}
