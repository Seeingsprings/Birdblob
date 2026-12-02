using System.Globalization;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal enum DropFrequency { Off, Occasional, Normal, Frequent }

internal static class AmbientDrops
{
    internal static DropFrequency Read(JsonObject settings, bool shiny)
    {
        var legacy = shiny && SaveFile.Read(settings, "autoTreasure", true) ? DropFrequency.Normal : DropFrequency.Off;
        var key = shiny ? "shinyDropFrequency" : "foodDropFrequency";
        return SaveFile.Read(settings, key, "") switch
        {
            "off" => DropFrequency.Off, "occasional" => DropFrequency.Occasional,
            "normal" => DropFrequency.Normal, "frequent" => DropFrequency.Frequent, _ => legacy
        };
    }

    internal static string Key(DropFrequency value) => value switch
    {
        DropFrequency.Occasional => "occasional", DropFrequency.Normal => "normal",
        DropFrequency.Frequent => "frequent", _ => "off"
    };

    internal static double Delay(DropFrequency value, bool shiny, Random random)
    {
        var (lo, hi) = (value, shiny) switch
        {
            (DropFrequency.Occasional, _) => (15, 25),
            (DropFrequency.Normal, true) => (5, 10),
            (DropFrequency.Normal, false) => (8, 12),
            (DropFrequency.Frequent, true) => (2, 4),
            (DropFrequency.Frequent, false) => (3, 5),
            _ => (0, 0)
        };
        return lo == 0 ? double.PositiveInfinity : 60 * (lo + (hi - lo) * random.NextDouble());
    }
}

internal static class CompanionCalendar
{
    internal const string Joined = "joinedLocalDate";
    internal const string LastWeekday = "lastWeekdayGreeting";
    internal static string Key(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static bool Parse(string value, out DateOnly day) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    internal static bool EnsureJoined(JsonObject profile, DateOnly today)
    {
        if (Parse(SaveFile.Read(profile, Joined, ""), out _)) return false;
        profile[Joined] = Key(today);
        return true;
    }

    internal static int Day(JsonObject profile, DateOnly today) =>
        Parse(SaveFile.Read(profile, Joined, ""), out var joined) ? Math.Max(1, today.DayNumber - joined.DayNumber + 1) : 1;
    internal static bool Milestone(int day) => day is 7 or 30 or 100;
    internal static bool Greeted(JsonObject save, DateOnly today) =>
        Parse(SaveFile.Read(save, LastWeekday, ""), out var last) && last >= today;
}

internal enum ClickReaction { Greet, Pet, Wait, Dodge }

internal sealed class BirdClicks
{
    private readonly Queue<double> recent = new(6);
    private double dodgeUntil, nextDodge;
    private bool petted;

    internal void Interrupt()
    {
        recent.Clear();
        petted = false;
        dodgeUntil = 0;
    }

    internal ClickReaction Tap(double now)
    {
        if (now < dodgeUntil) return ClickReaction.Wait;
        while (recent.TryPeek(out var first) && now - first > 3) recent.Dequeue();
        if (recent.Count == 0) petted = false;
        if (recent.Count == 6) recent.Dequeue();
        recent.Enqueue(now);
        if (recent.Count == 6 && now >= nextDodge)
        {
            Interrupt();
            dodgeUntil = now + .75;
            nextDodge = now + 8;
            return ClickReaction.Dodge;
        }
        if (petted) return ClickReaction.Wait;
        if (recent.Count < 3) return ClickReaction.Greet;
        petted = true;
        return ClickReaction.Pet;
    }
}
