using System.Buffers.Binary;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Birdblob.Windows;

internal sealed class Sprites : IDisposable
{
    internal sealed record Clip(string Resource, int Width, int Height, int Frames, double Fps, bool Loop, int X, int Y, string Key,
        Rectangle VisibleBounds = default);
    private sealed record Sheet(Bitmap Image)
    {
        public long Bytes { get; } = 4L * Image.Width * Image.Height;
        public double Used;
    }
    private const long SheetBudget = 6 * 1024 * 1024;
    private long sheetBytes;
    private readonly Dictionary<(string, string), Clip> clips = new();
    private readonly Dictionary<string, int> idleWidths = new();
    private readonly Dictionary<string, Sheet> sheets = new(StringComparer.Ordinal);
    private readonly Dictionary<int, Cursor> palms = [];
    private readonly BirdOutfits outfits = new();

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
        using var doveStream = Open("dove-manifest.json");
        using var doveManifest = JsonDocument.Parse(doveStream);
        using var specialStream = Open("special-manifest.json");
        using var specialManifest = JsonDocument.Parse(specialStream);
        foreach (var species in SaveFile.Species)
        {
            var source = species switch { "sparrow" => sparrowManifest, "dove" => doveManifest, _ => manifest };
            Load(species, source.RootElement.GetProperty(species), special: false);
            if (species != "dove") // The chick atlas already includes its own 67 and long-scritch poses.
                Load(species, specialManifest.RootElement.GetProperty(species), special: true);
        }
        var basis = clips[("crow", "pet_happy")];
        clips.Add(("crow", ScritchPose.Key), basis with { Key = ScritchPose.Key, Resource = "pose/crow",
            Frames = ScritchPose.Frames, Fps = ScritchPose.Fps, Loop = false });
    }

    private void Load(string species, JsonElement bird, bool special)
    {
        foreach (var (state, definition) in bird.GetProperty("animations").EnumerateObject().Select(p => (p.Name, p.Value)))
        {
            var file = definition.GetProperty("file").GetString()!.Split('/');
            var resource = special ? $"sheet/special/{file[^1]}" : $"sheet/{file[^2]}/{file[^1]}";
            var anchor = definition.GetProperty("anchor");
            var bounds = definition.TryGetProperty("visibleBounds", out var visible) ? Rectangle.FromLTRB(
                visible.GetProperty("left").GetInt32(), visible.GetProperty("top").GetInt32(),
                visible.GetProperty("right").GetInt32(), visible.GetProperty("bottom").GetInt32()) : Rectangle.Empty;
            clips.Add((species, state), new(resource,
                definition.GetProperty("frameWidth").GetInt32(), definition.GetProperty("frameHeight").GetInt32(),
                definition.GetProperty("frameCount").GetInt32(), definition.GetProperty("fps").GetDouble(),
                definition.GetProperty("loop").GetBoolean(), anchor.GetProperty("x").GetInt32(),
                anchor.GetProperty("y").GetInt32(), state, bounds));
        }
    }

    internal (Rectangle Up, Rectangle Down) RoachFootprints =>
        (RoachFootprint(BirdTricks.Roach), RoachFootprint(BirdTricks.RoachDown));

    private Rectangle RoachFootprint(string state)
    {
        var clip = clips[("heron", state)];
        var bounds = clip.VisibleBounds;
        if (bounds.IsEmpty) throw new InvalidDataException("The night heron pose has no visible bounds.");
        bounds.Offset(-clip.X, -clip.Y);
        return bounds;
    }

    internal Cursor Palm(float dpi)
    {
        var size = dpi >= 1.75f ? 64 : dpi >= 1.25f ? 48 : 32;
        if (!palms.TryGetValue(size, out var cursor))
        {
            using var file = new BinaryReader(Open($"cursor/palm-{size}.cur"));
            file.BaseStream.Position = 10;
            var hotspotX = file.ReadUInt16();
            var hotspotY = file.ReadUInt16();
            var length = file.ReadInt32();
            var imageOffset = file.ReadInt32();
            // Our single-image .cur puts the hotspot in its directory. A native cursor resource
            // puts it before the bitmap and lets us keep the chosen size without another DPI scale.
            var bits = new byte[length + 4];
            BinaryPrimitives.WriteUInt16LittleEndian(bits, hotspotX);
            BinaryPrimitives.WriteUInt16LittleEndian(bits.AsSpan(2), hotspotY);
            file.BaseStream.Position = imageOffset;
            file.BaseStream.ReadExactly(bits.AsSpan(4));
            var handle = CreateIconFromResourceEx(bits, (uint)bits.Length, false, 0x00030000, size, size, 0);
            if (handle == IntPtr.Zero) throw new Win32Exception();
            palms.Add(size, cursor = new Cursor(handle));
        }
        return cursor;
    }

    public Clip Definition(string species, string state) => clips.GetValueOrDefault((species, state)) ?? clips[(species, "idle")];
    internal int IdleWidth(string species, double now)
    {
        if (idleWidths.TryGetValue(species, out var width)) return width;
        var idle = Definition(species, "idle");
        if (!idle.VisibleBounds.IsEmpty) return idleWidths[species] = idle.VisibleBounds.Width;
        var image = Get(idle, now);
        var left = idle.Width;
        var right = -1;
        for (var x = 0; x < idle.Width; x++)
            for (var y = 0; y < idle.Height; y++)
                if (image.GetPixel(x, y).A >= 128) { left = Math.Min(left, x); right = x; break; }
        return idleWidths[species] = right >= left ? right - left + 1 : idle.Width / 2;
    }

    public int Count => sheets.Count;
    public static int Frame(Clip clip, double elapsed)
    {
        var frame = (int)(elapsed * clip.Fps);
        return clip.Loop ? frame % clip.Frames : Math.Min(clip.Frames - 1, frame);
    }
    public IEnumerable<Clip> Definitions => clips.Values;
    internal IEnumerable<(string Species, Clip Clip)> OutfitPoses =>
        clips.Select(entry => (entry.Key.Item1, entry.Value));

    public Bitmap Get(Clip clip, double now)
    {
        if (!sheets.TryGetValue(clip.Resource, out var sheet))
        {
            if (clip.Resource == "pose/crow")
            {
                var basis = Definition("crow", "pet_happy");
                sheet = new(ScritchPose.DrawSheet(Get(basis, now), basis));
            }
            else
            {
                using var stream = Open(clip.Resource);
                using var source = new Bitmap(stream);
                if (source.Width < clip.Frames * clip.Width || source.Height < clip.Height)
                    throw new InvalidDataException($"Invalid atlas dimensions: {clip.Resource}");
                sheet = new(source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppPArgb));
            }
            // Keep frequently drawn sheets and discard the least recent before retaining another.
            while (sheets.Count > 0 && sheetBytes + sheet.Bytes > SheetBudget)
                DropSheet(sheets.MinBy(pair => pair.Value.Used));
            sheets.Add(clip.Resource, sheet);
            sheetBytes += sheet.Bytes;
        }
        sheet.Used = now;
        return sheet.Image;
    }

    public void Trim(double now)
    {
        foreach (var (key, value) in sheets.ToArray())
            if (now - value.Used >= 30) DropSheet(new(key, value));
    }

    private void DropSheet(KeyValuePair<string, Sheet> sheet)
    {
        sheets.Remove(sheet.Key);
        sheetBytes -= sheet.Value.Bytes;
        sheet.Value.Image.Dispose();
    }

    public void Dispose()
    {
        Trim(double.PositiveInfinity);
        foreach (var cursor in palms.Values)
        {
            var handle = cursor.Handle;
            cursor.Dispose();
            DestroyCursor(handle);
        }
        palms.Clear();
    }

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

    internal Rectangle ChristmasHatBounds(string species, Clip pose, int frame, int scale, int x, int y, int facing)
    {
        if (!BirdOutfits.ShowsHat(pose.Key)) return Rectangle.Empty;
        var art = BirdOutfits.Art(species);
        var brim = outfits.Brim(species, pose, frame, scale, x, y, facing);
        return new(brim.X - (facing == 1 ? art.X : art.Width - art.X) * scale,
            brim.Y - art.Y * scale, art.Width * scale, art.Height * scale);
    }

    internal void DrawChristmasHat(Graphics graphics, string species, Clip pose, int frame, int scale,
        int x, int y, int facing, double now)
    {
        if (!BirdOutfits.ShowsHat(pose.Key)) return;
        var brim = outfits.Brim(species, pose, frame, scale, x, y, facing);
        Draw(graphics, BirdOutfits.Art(species), 0, scale, brim.X, brim.Y, facing, now);
    }

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr CreateIconFromResourceEx(byte[] bits, uint size, [MarshalAs(UnmanagedType.Bool)] bool icon,
        uint version, int width, int height, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyCursor(IntPtr cursor);
}
