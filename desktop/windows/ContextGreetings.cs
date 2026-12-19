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
    internal const string ChristmasId = "christmas";
    private const string GuideProgress = "calendarBubbleGuide";
    private const string Dates = "contextGreetingDates";
    private const string Prefix = "context/";

    internal enum Kind { Calendar, Night, Nightmare }

    private const CalendarGreetingCategories SolarTerms = CalendarGreetingCategories.SolarTerms,
        Mainland = CalendarGreetingCategories.MainlandHolidays, Western = CalendarGreetingCategories.WesternHolidays;
    private static readonly (CalendarGreetingCategories Category, string Key)[] CategoryKeys =
        [(SolarTerms, "solar-terms"), (Mainland, "mainland-holidays"), (Western, "western-holidays")];

    internal sealed record Season(string Id, string Zh, string ChineseLine, string Icon = "",
        CalendarGreetingCategories Categories = SolarTerms, string? En = null, string? EnglishLine = null)
    {
        internal bool Term => (Categories & SolarTerms) != 0;
        internal string Name(string language) => language == "en" ? En ?? Zh : Zh;
        internal string Line(string language)
        {
            var text = language == "en" ? EnglishLine ?? ChineseLine : ChineseLine;
            return Icon.Length == 0 ? text : $"{Icon} {text}";
        }
    }

    internal sealed record CalendarGreeting(string Text, IReadOnlyList<Season> Entries);

    private static readonly Season[] CalendarEntries =
    [
        new("new-year", "元旦", "元旦快乐！我在新年的第一页盖了个小爪印，剩下的我们慢慢写。", "🐾",
            Mainland | Western, "New Year", "Happy New Year! I left a little footprint on the first page. We can fill in the rest as we go."),
        new("valentine", "情人节", "情人节快乐！这根羽毛送给你。我挑了半天，就这根最软。", "💌",
            Western, "Valentine’s Day", "Happy Valentine’s Day! This feather is for you. I spent ages looking for the softest one."),
        new("national-day", "国庆节", "国庆节快乐！想出去就走走，想在家歇着，我给你留个座。", "🍂", Mainland),
        new("halloween", "万圣节", "万圣节快乐！不给零食我就把白布掀开……嘿，底下还是我呀。", "🎃",
            Western, "Halloween", "Happy Halloween! No treats? Then I’ll lift the sheet… Surprise, it’s still me under here."),
        new(ChristmasId, "圣诞节", "圣诞节快乐！树顶的星星够不着。来，我陪你在树下坐会儿。", "🎄",
            Western, "Christmas", "Merry Christmas! That star at the top is awfully high. Want to sit with me under the tree?"),
        new("lunar-eve", "除夕", "除夕好呀。今晚先吃几口喜欢的菜，这一年的事不用赶着想明白。", "🥟", Mainland),
        new("spring-festival", "春节", "春节快乐！我的红包不用太大，刚好能装下三粒小米就行。", "🧧", Mainland),
        new("lantern", "元宵节", "元宵节快乐！想和你一起提灯笼。我的要小一点，免得变成灯笼提着我。", "🏮", Mainland),
        new("dragon-boat", "端午节", "端午安康呀！粽叶怎么能绑得这么整齐？我一包就成了个草窝。", "🍃", Mainland),
        new("qixi", "七夕", "七夕快乐！鹊桥要是缺鸟，我也能去帮忙。可以带两份零嘴吗？", "🌉", Mainland),
        new("mid-autumn", "中秋节", "中秋节快乐！月亮像刚出炉的月饼。我给你留了个真的。", "🌕", Mainland),
        new("double-ninth", "重阳节", "重阳好呀。要是想起很久没见的人，问一句「最近好吗」就挺好。", "🌼", Mainland),
        new("labour-day", "劳动节", "劳动节快乐！我今天的活儿是理羽毛。你先歇着，我还有半边翅膀没理完。", "🐦", Mainland),
        new("lichun", "立春", "立春啦。我先探个脑袋，看看春天到了没。", "🌱"),
        new("yushui", "雨水", "雨水到了。你看那个小水坑，里面还揣着一朵云呢。", "💧"),
        new("jingzhe", "惊蛰", "今天惊蛰，泥土下面好像有虫翻了个身。嘘，我等它自己爬出来。", "🐛"),
        new("chunfen", "春分", "春分把白天和黑夜分得一样长。那最后这粒小米，咱俩也分一分？", "🌗"),
        new("qingming", "清明", "今天是清明。想起谁，就慢慢想吧，我陪你坐一会儿。", Categories: SolarTerms | Mainland),
        new("guyu", "谷雨", "谷雨到了，今天给小种子留个位置吧。它忙着长大，我还有一整碗呢。", "🌧️"),
        new("lixia", "立夏", "今天立夏。树荫底下有个好位置，我正用尾巴给你占着。", "🌳"),
        new("xiaoman", "小满", "小满啦，麦粒鼓起了小肚子。巧了，我刚吃饱，也鼓了一点。", "🌾"),
        new("mangzhong", "芒种", "芒种啦。挑三粒吧：一粒种下，一粒留着。咦，怎么只剩两粒了？", "🌿"),
        new("xiazhi", "夏至", "夏至的白天这么长，那我的午睡能不能也长一点？", "☀️"),
        new("xiaoshu", "小暑", "刚到小暑，我就试着用翅膀当扇子。能扇到我自己，已经很不错啦。", "💨"),
        new("dashu", "大暑", "大暑这么热，咱们比谁先找到阴凉吧。找到就坐下，别起来领奖了。", "⛱️"),
        new("liqiu", "立秋", "都立秋了，夏天好像还没走。没事，我给它留着座呢。", "🍁"),
        new("chushu", "处暑", "到了处暑，暑气应该在收行李了吧。别催，它还有一只拖鞋没找到。", "🧳"),
        new("bailu", "白露", "白露这天，草尖上有颗亮晶晶。今天这颗我不捡，让它晒会儿太阳。", "✨"),
        new("qiufen", "秋分", "秋分啦，白天一半，黑夜一半。我的小毯子倒是可以多分你一点。", "🌗"),
        new("hanlu", "寒露", "寒露的草叶到底多凉？我用一只脚试过了，另一只决定不参加。", "💧"),
        new("shuangjiang", "霜降", "霜降的叶边像撒了糖。我就啄了一下……嗯，没放糖。", "🍂"),
        new("lidong", "立冬", "立冬了，羽绒服就位！你问我什么时候穿的？我没脱过呀。", "🐦"),
        new("xiaoxue", "小雪", "今天是小雪。要是真飘下来一片，落我头上就算送了我顶帽子。", "❄️"),
        new("daxue", "大雪", "大雪到了。要是看到雪地里的小脚印走一半就没了，那只鸟多半飞走啦。", "🐾"),
        new("dongzhi", "冬至", "冬至好呀，今晚长一点。来坐坐，咱们慢慢吃个圆滚滚的汤圆。", "🥣"),
        new("xiaohan", "小寒", "小寒才到，我就把一只脚藏进羽毛里了。你找不到吧？这就对了。", "🧣"),
        new("dahan", "大寒", "大寒一过就快到春天啦。我先把它的座位暖一暖。", "🐣")
    ];
    private static readonly Dictionary<string, Season> ByName = CalendarEntries.ToDictionary(entry => entry.Zh);
    private static readonly HashSet<string> Icons = CalendarEntries.Select(entry => entry.Icon).Where(icon => icon.Length > 0).ToHashSet();

    internal static (string Icon, string Words) SplitIcon(string line)
    {
        var space = line.IndexOf(' ');
        if (space is > 0 and < 5 && Icons.Contains(line[..space])) return (line[..space], line[(space + 1)..]);
        return ("", line);
    }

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
            if (name is not null && ByName.TryGetValue(name, out var season) && (season.Categories & categories) != 0 &&
                !entries.Contains(season))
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
        return entries.Count == 0 ? null : new(string.Join("\n", entries.Select(entry => entry.Line(language))), entries);
    }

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
