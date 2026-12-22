using System.Text.Json;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed class ItemCatalog
{
    internal sealed record Food(string Id, string Zh, string Tw, string En, string Species, string[] EdibleBy);
    internal sealed record Treasure(string Id, string Zh, string Tw, string En, string Note, string NoteTw, string NoteEn);
    internal sealed record Character(string[] Name, string Zh, string Tw, string En, string[] Role, string[] Intro, double Speed,
        bool DayActive, float HopStep, float HopLift, double FlySpeed, double FlyTime, (string State, double Weight)[] Idle);
    private sealed record Pixel(string[] Rows, string[] Colors);
    private sealed record Rect(Color Color, float X, float Y, float Width, float Height);
    internal sealed record BubbleEntry(string Id, string Hint, string Group, string[] Text);
    internal sealed record DialogueLine(string Id, string Text);
    private sealed record BubbleData(Dictionary<string, BubbleEntry[]> Guide, Dictionary<string, Dictionary<string, string[]>> Banks,
        Dictionary<string, string[]> Hints);
    private static readonly JsonSerializerOptions Format = new() { PropertyNameCaseInsensitive = true };
    public static ItemCatalog Shared { get; } = new();
    public Food[] Foods { get; }
    public Treasure[] Treasures { get; }
    private readonly Dictionary<string, Rect[]> art = [];
    public Dictionary<string, Character> Characters { get; } = [];
    private readonly BubbleData bubbles;
    private readonly Dictionary<string, BubbleEntry> bubblesById;

    private ItemCatalog()
    {
        using var stream = Sprites.Open("item-data.json");
        using var document = JsonDocument.Parse(stream);
        var data = document.RootElement;
        Foods = Read<Food[]>("foods");
        Treasures = Read<Treasure[]>("treasures");
        foreach (var prop in data.GetProperty("characters").EnumerateObject())
        {
            var value = prop.Value;
            Characters.Add(prop.Name, new(
                value.GetProperty("name").Deserialize<string[]>()!, value.GetProperty("zh").GetString()!, value.GetProperty("tw").GetString()!,
                value.GetProperty("en").GetString()!, value.GetProperty("role").Deserialize<string[]>()!,
                value.GetProperty("intro").Deserialize<string[]>()!,
                value.GetProperty("speed").GetDouble(), value.GetProperty("dayActive").GetBoolean(),
                value.GetProperty("hopStep").GetSingle(), value.GetProperty("hopLift").GetSingle(),
                value.GetProperty("flySpeed").GetDouble(), value.GetProperty("flyTime").GetDouble(),
                value.GetProperty("idle").EnumerateArray().Select(x => (x[0].GetString()!, x[1].GetDouble())).ToArray()));
        }
        bubbles = Read<BubbleData>("bubbles");
        AddDialogue(bubbles);
        bubblesById = bubbles.Guide.Values.SelectMany(entries => entries).ToDictionary(entry => entry.Id);
        foreach (var (kind, image) in Read<Dictionary<string, Pixel>>("itemArt"))
        {
            var colors = image.Colors.Select(value => value == "" ? Color.Transparent : ColorTranslator.FromHtml(value)).ToArray();
            var cells = new List<Rect>();
            for (var y = 0; y < image.Rows.Length; y++)
            for (var x = 0; x < image.Rows[y].Length; x++)
            {
                var color = colors[image.Rows[y][x] - '0'];
                if (color.A > 0) cells.Add(new(color, x - image.Rows[0].Length / 2f, y - image.Rows.Length, 1, 1));
            }
            art.Add(kind, [.. cells]);
        }
        foreach (var food in data.GetProperty("foodArt").EnumerateObject())
            art.Add(food.Name, food.Value.EnumerateArray().Select(r =>
                new Rect(ColorTranslator.FromHtml(r[0].GetString()!), r[1].GetSingle() / 2, r[2].GetSingle() / 2,
                    r[3].GetSingle() / 2, r[4].GetSingle() / 2)).ToArray());
        return;

        T Read<T>(string key) => data.GetProperty(key).Deserialize<T>(Format)!;
    }

    private static void AddDialogue(BubbleData data)
    {
        using var stream = Sprites.Open("bubble-dialogue.json");
        var additions = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, Dictionary<string, string[]>>>>(stream)!;
        data.Hints.Add("caret_yield",
            ["开启避开输入光标，让小鸟为光标让路。", "開啟避開輸入游標，讓小鳥為游標讓路。", "Turn on text cursor avoidance and let a bird step aside for the cursor."]);
        foreach (var (species, scenes) in additions)
        {
            var banks = data.Banks[species];
            var entries = new List<BubbleEntry>();
            foreach (var (scene, tones) in scenes)
            {
                var group = scene is "midday" or "return_visit" ? "company" : "everyday";
                var variants = tones.Select(pair => new BubbleEntry($"{species}/{scene}/{pair.Key}", scene, group,
                    [pair.Value[0], pair.Value[0], pair.Value[1]])).ToArray();
                var ids = variants.Select(entry => entry.Id).ToArray();
                entries.AddRange(variants);
                Append(scene);
                if (scene == "pet") Append("scritches_content");
                if (scene == "food" && banks.ContainsKey("food_fish")) Append("food_fish");

                void Append(string bank) => banks[bank] = [.. banks.GetValueOrDefault(bank, []), .. ids];
            }
            data.Guide[species] = [.. data.Guide[species], .. entries];
        }
    }

    public double WalkSpeed(string species) => Characters[species].Speed;
    public IReadOnlyList<BubbleEntry> BubbleEntries(string species) => bubbles.Guide[species];
    public bool HasBubble(string species, string id) => id.StartsWith(species + "/", StringComparison.Ordinal) && bubblesById.ContainsKey(id);
    public bool HasUnheard(string species, string key, Func<string, bool> heard) =>
        bubbles.Banks[species].TryGetValue(key, out var ids) && ids.Any(id => !heard(id));
    public string Hint(string language, BubbleEntry entry) => Localize(language, bubbles.Hints[entry.Hint]);
    public static string Localize(string language, string[] texts) => texts[language == "en" ? 2 : 0];

    public DialogueLine? Line(string language, string species, string key, Random random, Queue<string>? history = null, Func<string, bool>? heard = null)
    {
        var bank = bubbles.Banks[species];
        if (!bank.TryGetValue(key, out var ids) || ids.Length == 0) return null;
        if (heard is not null)
        {
            var newIds = ids.Where(id => !heard(id)).ToArray();
            if (newIds.Length > 0) ids = newIds;
        }
        if (history is { Count: > 0 } && ids.Length > 1)
        {
            var fresh = ids.Where(id => !history.Contains(id)).ToArray();
            if (fresh.Length == 0) fresh = ids.Where(id => history.Last() != id).ToArray();
            if (fresh.Length > 0) ids = fresh;
        }
        return LocalLine(language, ids[random.Next(ids.Length)]);
    }

    public DialogueLine? ReplayLine(string language, string species, string id) =>
        HasBubble(species, id) ? LocalLine(language, id) : null;

    private DialogueLine LocalLine(string language, string id) => new(id, Localize(language, bubblesById[id].Text));

    public bool Draw(Graphics graphics, string kind, int x, int y, int scale)
    {
        if (!art.TryGetValue(kind, out var cells)) return false;
        using var brush = new SolidBrush(Color.Black);
        foreach (var cell in cells)
        {
            brush.Color = cell.Color;
            var left = (int)MathF.Round(cell.X * scale);
            var top = (int)MathF.Round(cell.Y * scale);
            graphics.FillRectangle(brush, x + left, y + top,
                Math.Max(1, (int)MathF.Round((cell.X + cell.Width) * scale) - left),
                Math.Max(1, (int)MathF.Round((cell.Y + cell.Height) * scale) - top));
        }
        return true;
    }

    public string[] CleanOrder(JsonNode? input) =>
        (input is JsonArray array ? array.OfType<JsonValue>().Select(n => n.TryGetValue<string>(out var id) ? id : null) : [])
        .OfType<string>().Where(id => Treasures.Any(t => t.Id == id))
        .Concat(Treasures.Select(t => t.Id)).Distinct(StringComparer.Ordinal).ToArray();

    public string PickTreasure(JsonArray collection, double draw, bool favorNew)
    {
        var weights = Treasures.Select(t => favorNew && Find(collection, t.Id) is null ? 2 : 1).ToArray();
        var ticket = Math.Clamp(draw, 0, 1) * weights.Sum();
        for (var i = 0; i < weights.Length; i++)
            if ((ticket -= weights[i]) < 0) return Treasures[i].Id;
        return Treasures[^1].Id;
    }

    public static JsonObject? Find(JsonArray collection, string id) =>
        collection.OfType<JsonObject>().FirstOrDefault(entry => SaveFile.Read(entry, "kind", "") == id);

    public bool Collect(JsonArray collection, string id)
    {
        if (!Treasures.Any(t => t.Id == id) || Find(collection, id) is not null) return false;
        collection.Add(new JsonObject { ["kind"] = id, ["count"] = 1 });
        return true;
    }
}
