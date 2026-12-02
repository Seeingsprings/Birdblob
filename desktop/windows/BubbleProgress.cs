using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed class BubbleProgress
{
    private sealed class SpeciesProgress
    {
        public readonly HashSet<string> Heard = new(StringComparer.Ordinal);
        public bool Affection, Celebrated;
    }

    private readonly Dictionary<string, SpeciesProgress> bySpecies = new(StringComparer.Ordinal);
    private readonly JsonObject save;
    private static ItemCatalog Catalog => ItemCatalog.Shared;

    public BubbleProgress(JsonObject save)
    {
        this.save = save;
        foreach (var species in SaveFile.Species)
        {
            var old = (save["bubbleGuide"] as JsonObject)?[species];
            var progress = bySpecies[species] = new();
            if ((old as JsonObject)?["heard"] is JsonArray ids)
                foreach (var value in ids.OfType<JsonValue>())
                    if (value.TryGetValue<string>(out var id) && Catalog.HasBubble(species, id)) progress.Heard.Add(id);
            progress.Affection = SaveFile.Read(old, "affection", false) || progress.Heard.Count == Catalog.BubbleEntries(species).Count;
            progress.Celebrated = progress.Affection && SaveFile.Read(old, "celebrated", false);
        }
    }

    public bool Heard(string species, string id) => bySpecies[species].Heard.Contains(id);
    public bool Heard(string id) => bySpecies.TryGetValue(id.Split('/', 2)[0], out var state) && state.Heard.Contains(id);
    public int Count(string species) => bySpecies[species].Heard.Count;
    public bool Affection(string species) => bySpecies[species].Affection;
    public bool Pending(string species) => Affection(species) && !bySpecies[species].Celebrated;

    // Call only after the desktop bubble has actually been presented.
    public bool Observe(string species, string id)
    {
        var progress = bySpecies[species];
        if (!Catalog.HasBubble(species, id) || !progress.Heard.Add(id)) return false;
        if (progress.Heard.Count == Catalog.BubbleEntries(species).Count) progress.Affection = true;
        Write(species, progress);
        return true;
    }

    public bool Celebrate(string species)
    {
        if (!Pending(species)) return false;
        bySpecies[species].Celebrated = true;
        Write(species, bySpecies[species]);
        return true;
    }

    private void Write(string species, SpeciesProgress progress)
    {
        if (save["bubbleGuide"] is not JsonObject guide) save["bubbleGuide"] = guide = new();
        guide[species] = new JsonObject {
            ["heard"] = new JsonArray(progress.Heard.Order(StringComparer.Ordinal).Select(id => (JsonNode?)JsonValue.Create(id)).ToArray()),
            ["affection"] = progress.Affection, ["celebrated"] = progress.Celebrated
        };
    }
}
