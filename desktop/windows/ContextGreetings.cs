using System.Globalization;
using System.Text.Json.Nodes;
using Lunar;

namespace Birdblob.Windows;

internal static class ContextGreetings
{
    internal const string CalendarEnabled = "calendarGreetings";
    internal const string NightEnabled = "lateNightGreetings";
    private const string Dates = "contextGreetingDates";
    private const string Prefix = "context/";

    internal enum Kind { Calendar, Night, Weather }

    internal static string Channel(Kind kind) => kind switch
    {
        Kind.Calendar => "calendar",
        Kind.Night => "late-night",
        Kind.Weather => "weather",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    internal static string Token(Kind kind, DateOnly date) => Prefix + Channel(kind) + "/" + CompanionCalendar.Key(date);

    internal static bool Seen(JsonObject save, Kind kind, DateOnly date) =>
        TryDate(SaveFile.Read(save[Dates], Channel(kind), ""), out var last) && last >= date;

    internal static bool RecordPresented(JsonObject save, string token)
    {
        if (!token.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        foreach (var kind in Enum.GetValues<Kind>())
        {
            var start = Prefix + Channel(kind) + "/";
            if (!token.StartsWith(start, StringComparison.Ordinal) || !TryDate(token[start.Length..], out var day)) continue;
            if (!Seen(save, kind, day))
            {
                if (save[Dates] is not JsonObject dates) save[Dates] = dates = new();
                dates[Channel(kind)] = CompanionCalendar.Key(day);
            }
            return true;
        }
        return false;
    }

    private static bool TryDate(string value, out DateOnly day) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    internal static DateOnly? NightOf(DateTime local) => local.Hour switch
    {
        >= 23 => DateOnly.FromDateTime(local),
        < 5 when local.Date > DateTime.MinValue.Date => DateOnly.FromDateTime(local.AddDays(-1)),
        _ => null
    };

    internal static string? CalendarLine(DateTime local, string language)
    {
        if (local.Hour is < 7 or >= 23) return null;
        var date = DateOnly.FromDateTime(local);
        var western = (date.Month, date.Day) switch
        {
            (1, 1) => ("元旦", "元旦", "Happy New Year! I’m glad you’re here."),
            (2, 14) => ("情人节", "情人節", "Happy Valentine’s Day! A little chirp for you."),
            (10, 31) => ("万圣节", "萬聖節", "Happy Halloween! I saved you a tiny treat."),
            (12, 25) => ("圣诞节", "聖誕節", "Merry Christmas! Come sit by me for a bit."),
            _ => default
        };
        if (language == "en") return western.Item3;

        var traditional = language == "zh-TW";
        var festivals = new List<string>(3);
        if (western.Item1 is not null) festivals.Add(traditional ? western.Item2! : western.Item1);
        if ((date.Month, date.Day) == (10, 1)) festivals.Add(traditional ? "國慶節" : "国庆节");

        // Use the standard Chinese civil calendar for this date; the device chooses when its own day starts.
        if (date.Year is >= 1901 and <= 2100)
        {
            var solar = Solar.FromDate(date.ToDateTime(TimeOnly.MinValue));
            var lunar = solar.Lunar;
            var east = (lunar.Month, lunar.Day) switch
            {
                (1, 1) => traditional ? "春節" : "春节",
                (1, 15) => traditional ? "元宵節" : "元宵节",
                (5, 5) => traditional ? "端午節" : "端午节",
                (7, 7) => "七夕",
                (8, 15) => traditional ? "中秋節" : "中秋节",
                (9, 9) => traditional ? "重陽節" : "重阳节",
                (12 or -12, >= 29) when solar.NextDay(1).Lunar is { Month: 1, Day: 1 } => "除夕",
                _ => null
            };
            if (east is not null) festivals.Add(east);
            var term = lunar.JieQi;
            if (term == "清明") festivals.Add("清明");
            else if (term.Length > 0)
            {
                if (traditional) term = term switch
                {
                    "惊蛰" => "驚蟄", "谷雨" => "穀雨", "小满" => "小滿", "芒种" => "芒種", "处暑" => "處暑", _ => term
                };
                if (festivals.Count == 0) return traditional
                    ? $"今天是{term}。我們又一起走過了一個節氣。" : $"今天是{term}。我们又一起走过了一个节气。";
                festivals.Add(term);
            }
        }

        return festivals.Count == 0 ? null : traditional
            ? $"今天是{string.Join("、", festivals)}。來，陪你坐一會兒。"
            : $"今天是{string.Join("、", festivals)}。来，陪你坐一会儿。";
    }
}
