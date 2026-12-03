using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Text.Json;

namespace Birdblob.Windows;

internal sealed class Sprites : IDisposable
{
    internal sealed record Clip(string Resource, int Width, int Height, int Frames, double Fps, bool Loop, int X, int Y, string Key);
    private sealed record Sheet(Bitmap Image) { public double Used; }
    private readonly Dictionary<(string, string), Clip> clips = new();
    private readonly Dictionary<string, Sheet> sheets = new(StringComparer.Ordinal);

    private static readonly Assembly Assets = typeof(Sprites).Assembly;
    private static readonly Dictionary<string, string> ResourceNames = Assets.GetManifestResourceNames()
        .ToDictionary(name => name.Replace('\\', '/'), StringComparer.Ordinal);
    internal static Stream Open(string name) =>
        ResourceNames.TryGetValue(name, out var actual) && Assets.GetManifestResourceStream(actual) is { } stream
            ? stream : throw new InvalidDataException($"Embedded asset is missing: {name}");

    public Sprites()
    {
        using var stream = Open("manifest.json");
        using var manifest = JsonDocument.Parse(stream);
        using var sparrowStream = Open("sparrow-manifest.json");
        using var sparrowManifest = JsonDocument.Parse(sparrowStream);
        foreach (var species in SaveFile.Species)
        foreach (var property in (species == "sparrow" ? sparrowManifest : manifest).RootElement.GetProperty(species).GetProperty("animations").EnumerateObject())
        {
            var state = property.Name;
            var definition = property.Value;
            var file = definition.GetProperty("file").GetString()!.Split('/');
            var anchor = definition.GetProperty("anchor");
            clips.Add((species, state), new(
                "sheet/" + string.Join('/', file[^2], file[^1]),
                definition.GetProperty("frameWidth").GetInt32(), definition.GetProperty("frameHeight").GetInt32(),
                definition.GetProperty("frameCount").GetInt32(), definition.GetProperty("fps").GetDouble(),
                definition.GetProperty("loop").GetBoolean(), anchor.GetProperty("x").GetInt32(),
                anchor.GetProperty("y").GetInt32(), state));
        }
    }

    public Clip Definition(string species, string state) => clips.GetValueOrDefault((species, state)) ?? clips[(species, "idle")];
    public int Count => sheets.Count;
    public static int Frame(Clip clip, double elapsed)
    {
        var frame = (int)(elapsed * clip.Fps);
        return clip.Loop ? frame % clip.Frames : Math.Min(clip.Frames - 1, frame);
    }
    public IEnumerable<Clip> Definitions => clips.Values;

    public Bitmap Get(Clip clip, double now)
    {
        if (!sheets.TryGetValue(clip.Resource, out var sheet))
        {
            using var stream = Open(clip.Resource);
            using var source = new Bitmap(stream);
            if (source.Width < clip.Frames * clip.Width || source.Height < clip.Height)
                throw new InvalidDataException($"Invalid atlas dimensions: {clip.Resource}");
            sheet = new(source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppPArgb));
            sheets.Add(clip.Resource, sheet);
        }
        sheet.Used = now;
        return sheet.Image;
    }

    public void Trim(double now)
    {
        foreach (var (key, value) in sheets.ToArray())
            if (now - value.Used >= 30) { sheets.Remove(key); value.Image.Dispose(); }
    }

    public void Dispose() => Trim(double.PositiveInfinity);

    public void Draw(Graphics graphics, Clip clip, int frame, int scale, int anchorX, int anchorY, int direction, double now)
    {
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        var previous = graphics.Save();
        graphics.TranslateTransform(anchorX, anchorY);
        graphics.ScaleTransform(direction, 1);
        graphics.DrawImage(Get(clip, now), new Rectangle(-clip.X * scale, -clip.Y * scale, clip.Width * scale, clip.Height * scale),
            frame * clip.Width, 0, clip.Width, clip.Height, GraphicsUnit.Pixel);
        graphics.Restore(previous);
    }
}
