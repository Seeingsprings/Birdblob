using System.Text.Json;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed class BirdOutfits
{
    internal const string Field = "outfit";
    internal const string ChristmasHat = "christmas-hat";
    private const string InviteField = "inviteOutfits";

    private static readonly Sprites.Clip standard = Hat("standard", 31, 21, 22, 12);
    private static readonly Sprites.Clip slim = Hat("slim", 28, 19, 20, 11);
    private static readonly Sprites.Clip small = Hat("small", 26, 18, 18, 10);
    private readonly Dictionary<string, Dictionary<string, Point[]>> anchors = new(StringComparer.Ordinal);

    internal BirdOutfits()
    {
        using var file = Sprites.Open("outfits/christmas-hat-anchors.json");
        using var document = JsonDocument.Parse(file);
        foreach (var species in SaveFile.Species)
        {
            var poses = new Dictionary<string, Point[]>(StringComparer.Ordinal);
            foreach (var pose in document.RootElement.GetProperty(species).EnumerateObject())
            {
                var coordinates = pose.Value.EnumerateArray().Select(value => value.GetInt32()).ToArray();
                if (coordinates.Length == 0 || coordinates.Length % 2 != 0)
                    throw new InvalidDataException($"Invalid hat coordinates for {species}/{pose.Name}.");
                var points = new Point[coordinates.Length / 2];
                for (var i = 0; i < points.Length; i++)
                    points[i] = new(coordinates[2 * i], coordinates[2 * i + 1]);
                poses.Add(pose.Name, points);
            }
            anchors.Add(species, poses);
        }
    }

    internal static bool WearsHat(JsonObject profile) => SaveFile.Read(profile, Field, "") == ChristmasHat;

    internal static void SetHat(JsonObject profile, bool wear)
    {
        if (wear) profile[Field] = ChristmasHat;
        else profile.Remove(Field);
    }

    internal static bool HatForInvite(JsonObject save, string species) =>
        SaveFile.Read(save[InviteField], species, "") == ChristmasHat;

    internal static void SetInviteHat(JsonObject save, string species, bool wear)
    {
        if (save[InviteField] is not JsonObject presets)
        {
            if (!wear) return;
            save[InviteField] = presets = new();
        }
        if (wear) presets[species] = ChristmasHat;
        else if (presets.Remove(species) && presets.Count == 0) save.Remove(InviteField);
    }

    internal static void NormalizeInvites(JsonObject save)
    {
        if (save[InviteField] is JsonObject presets)
        {
            foreach (var (species, _) in presets.ToArray())
                if (!SaveFile.Species.Contains(species) || !HatForInvite(save, species)) presets.Remove(species);
            if (presets.Count > 0) return;
        }
        save.Remove(InviteField);
    }

    internal static bool ShowsHat(string pose) => pose is not (BirdTricks.Roach or BirdTricks.RoachDown);
    internal static int Headroom(string species) => species == "heron" ? 3 : 0;
    internal static Sprites.Clip Art(string species) => species switch { "heron" => slim, "sparrow" => small, _ => standard };

    private static Sprites.Clip Hat(string style, int width, int height, int brimX, int brimY) =>
        new($"outfits/christmas-hat-{style}.png", width, height, 1, 0, true, brimX, brimY, ChristmasHat);

    // Points are bottom centres of the brim in pose-atlas coordinates.
    internal Point Brim(string species, Sprites.Clip pose, int frame, int scale, int x, int y, int facing)
    {
        var byPose = anchors[species];
        var positions = byPose.GetValueOrDefault(pose.Key) ?? byPose["default"];
        var brim = positions[positions.Length == 1 ? 0 : frame];
        return new(x + (brim.X - pose.X) * scale * facing, y + (brim.Y - pose.Y) * scale);
    }
}
