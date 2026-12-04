using System.Globalization;
using System.Text.Json.Nodes;
using Lunar;

namespace Birdblob.Windows;

[Flags]
internal enum CalendarGreetingCategories
{
    None = 0,
    SolarTerms = 1,
    MainlandHolidays = 2,
    WesternHolidays = 4,
    All = SolarTerms | MainlandHolidays | WesternHolidays
}

internal static class ContextGreetings
{
    private const string CategorySetting = "calendarGreetingCategories";
    private const string LegacyCalendar = "calendarGreetings", LegacyNight = "lateNightGreetings";
    internal const string GuideKey = "seasonal";
    private const string GuideProgress = "calendarBubbleGuide";
    private const string Dates = "contextGreetingDates";
    private const string Prefix = "context/";

    internal enum Kind { Calendar, Night, Weather, Nightmare }

    private const CalendarGreetingCategories SolarTerms = CalendarGreetingCategories.SolarTerms,
        Mainland = CalendarGreetingCategories.MainlandHolidays, Western = CalendarGreetingCategories.WesternHolidays;
    private static readonly (CalendarGreetingCategories Category, string Key)[] CategoryKeys =
        [(SolarTerms, "solar-terms"), (Mainland, "mainland-holidays"), (Western, "western-holidays")];

    internal sealed record Season(string Id, string Zh, CalendarGreetingCategories Categories = SolarTerms,
        string? En = null, string? EnglishLine = null)
    {
        internal bool Term => (Categories & SolarTerms) != 0;
        internal string Name(string language) => language == "en" ? En ?? Zh : Zh;
        internal string Line(string language) => language == "en" && EnglishLine is { } english ? english : ChineseLine([this]);
    }

    internal sealed record CalendarGreeting(string Text, IReadOnlyList<Season> Entries);

    private static readonly Season[] CalendarEntries =
    [
        new("new-year", "元旦", Mainland | Western, "New Year", "Happy New Year! I’m glad you’re here."),
        new("valentine", "情人节", Western, "Valentine’s Day", "Happy Valentine’s Day! A little chirp for you."),
        new("national-day", "国庆节", Mainland),
        new("halloween", "万圣节", Western, "Halloween", "Happy Halloween! I saved you a tiny treat."),
        new("christmas", "圣诞节", Western, "Christmas", "Merry Christmas! Come sit by me for a bit."),
        new("lunar-eve", "除夕", Mainland), new("spring-festival", "春节", Mainland), new("lantern", "元宵节", Mainland),
        new("dragon-boat", "端午节", Mainland), new("qixi", "七夕", Mainland), new("mid-autumn", "中秋节", Mainland),
        new("double-ninth", "重阳节", Mainland), new("labour-day", "劳动节", Mainland),
        new("lichun", "立春"), new("yushui", "雨水"), new("jingzhe", "惊蛰"), new("chunfen", "春分"),
        new("qingming", "清明", SolarTerms | Mainland), new("guyu", "谷雨"), new("lixia", "立夏"), new("xiaoman", "小满"),
        new("mangzhong", "芒种"), new("xiazhi", "夏至"), new("xiaoshu", "小暑"), new("dashu", "大暑"),
        new("liqiu", "立秋"), new("chushu", "处暑"), new("bailu", "白露"), new("qiufen", "秋分"),
        new("hanlu", "寒露"), new("shuangjiang", "霜降"), new("lidong", "立冬"), new("xiaoxue", "小雪"),
        new("daxue", "大雪"), new("dongzhi", "冬至"), new("xiaohan", "小寒"), new("dahan", "大寒")
    ];
    private static readonly Dictionary<string, Season> ByName = CalendarEntries.ToDictionary(entry => entry.Zh);

    internal static CalendarGreetingCategories ReadCategories(JsonObject settings)
    {
        if (settings[CategorySetting] is not JsonArray selected)
            return SaveFile.Read(settings, LegacyCalendar, false) ? CalendarGreetingCategories.All : CalendarGreetingCategories.None;
        var categories = CalendarGreetingCategories.None;
        foreach (var value in selected.OfType<JsonValue>())
            if (value.TryGetValue<string>(out var key))
                foreach (var (category, name) in CategoryKeys)
                    if (key == name) categories |= category;
        return categories;
    }

    internal static void WriteCategories(JsonObject settings, CalendarGreetingCategories categories)
    {
        var selected = new JsonArray();
        foreach (var (category, name) in CategoryKeys)
            if ((categories & category) != 0) selected.Add(name);
        settings[CategorySetting] = selected;
        settings.Remove(LegacyCalendar);
    }

    internal static void MigrateSettings(JsonObject settings)
    {
        if (settings.ContainsKey(LegacyCalendar)) WriteCategories(settings, ReadCategories(settings));
        settings.Remove(LegacyNight);
    }

    internal static CalendarGreetingCategories ForLanguage(CalendarGreetingCategories categories, string language) =>
        language == "en" ? categories & Western : categories;

    internal static IEnumerable<Season> Guide(string language) =>
        CalendarEntries.Where(entry => language != "en" || entry.En is not null);

    internal static bool Heard(JsonObject save, string id) => SaveFile.Read(save[GuideProgress], id, false);

    internal static bool Observe(JsonObject save, IReadOnlyList<Season> entries)
    {
        var added = false;
        foreach (var entry in entries)
        {
            if (Heard(save, entry.Id)) continue;
            if (save[GuideProgress] is not JsonObject heard) save[GuideProgress] = heard = new();
            heard[entry.Id] = true;
            added = true;
        }
        return added;
    }

    internal static string Channel(Kind kind) => kind switch
    {
        Kind.Calendar => "calendar",
        Kind.Night => "late-night",
        Kind.Weather => "weather",
        Kind.Nightmare => "nightmare",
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
            if (!TryToken(kind, token, out var day)) continue;
            if (!Seen(save, kind, day))
            {
                if (save[Dates] is not JsonObject dates) save[Dates] = dates = new();
                dates[Channel(kind)] = CompanionCalendar.Key(day);
            }
            return true;
        }
        return false;
    }

    internal static bool TryToken(Kind kind, string token, out DateOnly day)
    {
        day = default;
        var start = Prefix + Channel(kind) + "/";
        return token.StartsWith(start, StringComparison.Ordinal) && TryDate(token[start.Length..], out day);
    }

    internal static bool TryDate(string value, out DateOnly day) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    internal static DateOnly? NightOf(DateTime local) => local.Hour switch
    {
        >= 23 => DateOnly.FromDateTime(local),
        < 5 when local.Date > DateTime.MinValue.Date => DateOnly.FromDateTime(local.AddDays(-1)),
        _ => null
    };

    internal static string CalendarPreviewLine(string holiday, string language) => ByName[holiday].Line(language);

    internal static string? CalendarLine(DateTime local, string language) => Calendar(local, language)?.Text;

    internal static CalendarGreeting? Calendar(DateTime local, string language,
        CalendarGreetingCategories categories = CalendarGreetingCategories.All)
    {
        categories = ForLanguage(categories, language);
        if (categories == CalendarGreetingCategories.None || local.Hour is < 7 or >= 23) return null;
        var date = DateOnly.FromDateTime(local);
        var entries = new List<Season>(3);
        void Add(string? name)
        {
            if (name is not null && ByName.TryGetValue(name, out var season) && (season.Categories & categories) != 0)
                entries.Add(season);
        }
        Add((date.Month, date.Day) switch
        {
            (1, 1) => "元旦", (2, 14) => "情人节", (5, 1) => "劳动节", (10, 1) => "国庆节",
            (10, 31) => "万圣节", (12, 25) => "圣诞节",
            _ => null
        });

        // Use the standard Chinese civil calendar for this date; the device chooses when its own day starts.
        if ((categories & (SolarTerms | Mainland)) != 0 && date.Year is >= 1901 and <= 2100)
        {
            var solar = Solar.FromDate(date.ToDateTime(TimeOnly.MinValue));
            var lunar = solar.Lunar;
            var east = (lunar.Month, lunar.Day) switch
            {
                (1, 1) => "春节",
                (1, 15) => "元宵节",
                (5, 5) => "端午节",
                (7, 7) => "七夕",
                (8, 15) => "中秋节",
                (9, 9) => "重阳节",
                (12 or -12, >= 29) when solar.NextDay(1).Lunar is { Month: 1, Day: 1 } => "除夕",
                _ => null
            };
            Add(east);
            Add(lunar.JieQi);
        }
        return entries.Count == 0 ? null : new(language == "en" ? entries[0].Line(language) : ChineseLine(entries), entries);
    }

    private static string ChineseLine(IReadOnlyList<Season> entries) =>
        entries.Count == 1 && entries[0].Term && entries[0].Id != "qingming"
            ? $"今天是{entries[0].Zh}。我们又一起走过了一个节气。"
            : $"今天是{string.Join("、", entries.Select(entry => entry.Zh))}。来，陪你坐一会儿。";

    internal static int? LastNightmare(JsonObject profile) =>
        TryDate(SaveFile.Read(profile, Channel(Kind.Nightmare), ""), out var day) ? day.DayNumber : null;

    internal static bool NightmareReady(JsonObject profile, DateOnly today) =>
        CompanionCalendar.Day(profile, today) >= 8 && today.DayNumber - (LastNightmare(profile) ?? 0) >= 7;

    internal static string NightmareLine(string species, string language)
    {
        var (zh, en, action, englishAction) = species switch
        {
            "crow" => ("乌鸦", "crows", "去翻叶子找亮晶晶", "look for shinies under the leaves"),
            "heron" => ("夜鹭", "night herons", "去水边抓小鱼", "catch little fish by the water"),
            "gull" => ("海鸥", "gulls", "去码头整点薯条", "get fries at the pier"),
            "sparrow" => ("麻雀", "sparrows", "去翻叶子找小米", "look for millet under the leaves"),
            _ => ("斑鸠", "spotted doves", "一起晒太阳", "sit in the sunshine")
        };
        return language == "en"
            ? $"You’re awake! I think you had a bad dream. You were mumbling about studying, exams, work, and making conversation. You said life was hard. But we’re {en}! Did you eat a bad bug? Rest for a bit, then let’s {englishAction}."
            : $"你醒啦？你刚才好像做噩梦了，一直念叨学习、考试、工作、社交，还说「活着好难」。可我们是{zh}呀。是不是吃到坏虫子啦？先歇一会儿，我们{action}吧！";
    }
}
