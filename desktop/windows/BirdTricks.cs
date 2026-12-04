using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal static class BirdTricks
{
    internal const string SixSeven = "special_67", Roach = "special_roach";
    internal const string RoachDown = "special_roach_down";
    internal static bool Is(string state) => state is SixSeven or Roach;
    internal static bool CanPerform(string species, string state) =>
        state == SixSeven || state == Roach && species == "heron";
    internal const double DanceDuration = 16d / 12;
}

internal enum BubbleFrequency { Off, Occasional, Normal, Frequent }

internal static class AmbientBubbles
{
    internal const string Setting = "ambientBubbleFrequency";
    internal static BubbleFrequency Read(JsonObject settings) => SaveFile.Read(settings, Setting, "normal") switch
    {
        "off" => BubbleFrequency.Off, "occasional" => BubbleFrequency.Occasional, "frequent" => BubbleFrequency.Frequent,
        _ => BubbleFrequency.Normal
    };

    internal static double Delay(BubbleFrequency frequency, Random random, bool dance = false)
    {
        if (frequency == BubbleFrequency.Off) return double.PositiveInfinity;
        var (min, max) = (frequency, dance) switch
        {
            (BubbleFrequency.Occasional, false) => (180, 300),
            (BubbleFrequency.Frequent, false) => (30, 60),
            (BubbleFrequency.Occasional, true) => (960, 1800),
            (BubbleFrequency.Frequent, true) => (240, 480),
            (_, true) => (480, 900),
            _ => (90, 150)
        };
        return min + random.NextDouble() * (max - min);
    }
}
