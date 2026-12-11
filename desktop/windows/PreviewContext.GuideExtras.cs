namespace Birdblob.Windows;

internal sealed record BubbleGuideExtra(string Id, string Name, string Text, string Group, bool Shared = false,
    bool Sample = false, double? Duration = null);

internal sealed partial class PreviewContext
{
    private IEnumerable<BubbleGuideExtra> GuideExtras(string species)
    {
        if (!SaveFile.Species.Contains(species)) yield break;
        yield return new("special/nightmare", T("噩梦早安", "Nightmare greeting"),
            ContextGreetings.NightmareLine(species, Language), "company", Duration: 18);
        yield return new("special/night", T("深夜关心", "Late-night check-in"), NightCareLine(), "company", Shared: true);
        yield return new("special/affection", T("亲密回应", "Affection"), AffectionLine(species), "company");
        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var name = day == DayOfWeek.Thursday && Language == "zh-CN"
                ? "星期四玩笑" : T("星期" + "日一二三四五六"[(int)day] + "问候", $"{day} greeting");
            yield return new($"special/weekday/{(int)day}", name, WeekdayLine(species, day, 8), "company");
        }
        yield return new("special/milestone", T("相伴纪念日", "Companion milestone"),
            WeekdayLine(species, DayOfWeek.Monday, 7), "company", Sample: true);
        if (Language == "zh-CN")
            yield return new("special/thursday-milestone", "星期四相伴纪念日",
                WeekdayLine(species, DayOfWeek.Thursday, 7), "company", Sample: true);
        yield return new("special/67", "67", SixSevenLine(), "habits", Shared: true);
        yield return new("special/intro", T("初见提示", "First interaction tip"), TipLine(false), "everyday", Shared: true);
        yield return new("special/pet-tip", T("摸摸提示", "Scritches tip"), TipLine(true), "pet", Shared: true);
    }
}
