namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string GreetingPreviewChannel = "greeting-preview";
    private Func<DateTime>? localClock;
    private Func<bool> recentDesktopActivity = DesktopActivity.HasRecentInput;
    private double nextDesktopActivityProbe;
    private (DateOnly Day, string Language, CalendarGreetingCategories Categories)? calendarCacheKey;
    private ContextGreetings.CalendarGreeting? cachedCalendar;
    private (BirdSpriteWindow Speaker, DateOnly Day, IReadOnlyList<ContextGreetings.Season> Entries)? pendingCalendar;

    private bool TryContextGreeting(DateTime local)
    {
        if (!SaveFile.Read(Settings, "bubbles", true)) return false;
        var language = Language;
        var categories = ContextGreetings.ForLanguage(ContextGreetings.ReadCategories(Settings), language);
        var today = DateOnly.FromDateTime(local);
        var night = ContextGreetings.NightOf(local);
        var nightDue = night is { } nightDate && activeTime >= nextDesktopActivityProbe &&
            !ContextGreetings.Seen(data, ContextGreetings.Kind.Night, nightDate);
        var calendarDue = categories != CalendarGreetingCategories.None && local.Hour is >= 7 and < 23 &&
            !ContextGreetings.Seen(data, ContextGreetings.Kind.Calendar, today);
        var nightmareDue = Companionship.Window(local)?.Kind == "morning" &&
            !ContextGreetings.Seen(data, ContextGreetings.Kind.Nightmare, today);
        if (!calendarDue && !nightDue && !nightmareDue) return false;
        if (measurementMode || returnPending || motions.Any(AwaitsFirstMeeting) || birds.Any(b => b.Speaking)) return false;
        var eligible = birds.Where(b => CompanyAvailable(b.Motion) && !items.IsBusy(b.Motion))
            .OrderBy(b => (Array.IndexOf(SaveFile.Species, b.Motion.Species) + today.DayNumber) % SaveFile.Species.Length)
            .ToArray();
        var speaker = eligible.FirstOrDefault();
        if (speaker is null) return false;

        if (nightDue && night is { } tonight)
        {
            nextDesktopActivityProbe = activeTime + 15;
            if (recentDesktopActivity())
                return SpeakContextGreeting(speaker, ContextGreetings.Kind.Night, tonight, NightCareLine());
        }

        if (calendarDue)
        {
            var key = (today, language, categories);
            if (calendarCacheKey != key)
            {
                calendarCacheKey = key;
                cachedCalendar = ContextGreetings.Calendar(local, language, categories);
            }
            if (cachedCalendar is { } greeting && SpeakContextGreeting(speaker, ContextGreetings.Kind.Calendar, today,
                greeting.Text, christmas: greeting.Entries.Any(entry => entry.Id == ContextGreetings.ChristmasId)))
            {
                pendingCalendar = (speaker, today, greeting.Entries);
                return true;
            }
        }
        if (nightmareDue && eligible.Where(b => ContextGreetings.NightmareReady(b.Motion.Profile, today))
            .OrderBy(b => ContextGreetings.LastNightmare(b.Motion.Profile) ?? int.MinValue).FirstOrDefault() is { } friend)
            return SpeakNightmare(friend, ContextGreetings.Channel(ContextGreetings.Kind.Nightmare),
                ContextGreetings.Token(ContextGreetings.Kind.Nightmare, today));
        return false;
    }

    private string NightCareLine() => T("还没睡呀？有心事的话，我陪你一会儿。",
        "Still awake? If something’s on your mind, I can sit with you.");

    private bool SpeakNightmare(BirdSpriteWindow bird, string channel, string? id = null) =>
        bird.Speak(ContextGreetings.NightmareLine(bird.Motion.Species, Language), 18, priority: 2,
            id: id, channel: channel, wrapped: true);

    private bool SpeakContextGreeting(BirdSpriteWindow speaker, ContextGreetings.Kind kind, DateOnly date,
        string line, bool christmas = false)
    {
        var seasonal = kind == ContextGreetings.Kind.Calendar;
        return speaker.Speak(line, seasonal ? SeasonalSpeechSeconds(line) : SpeechSeconds(line), priority: 0,
            id: ContextGreetings.Token(kind, date), channel: ContextGreetings.Channel(kind), wrapped: seasonal,
            christmasGreeting: christmas);
    }

    private double SeasonalSpeechSeconds(string line) => Math.Clamp(
        line.Length / (Language == "en" ? 15.0 : 5.0) + 2, 6, 24);

    private void ClearContextGreeting(ContextGreetings.Kind kind)
    {
        if (kind == ContextGreetings.Kind.Calendar) pendingCalendar = null;
        foreach (var bird in birds)
            if (bird.InSpeechChannel(ContextGreetings.Channel(kind))) bird.ClearSpeech();
    }

    private BirdSpriteWindow? GreetingPreviewSpeaker()
    {
        if (!Program.LocalPreview || hidden || !SaveFile.Read(Settings, "bubbles", true)) return null;
        var selected = birdhouse is { Visible: true } ? houseView?.Selected?.Id : null;
        return birds.Find(b => b.Visible && b.Motion.Id == selected) ?? birds.Find(b => b.Visible);
    }

    private MenuChoice GreetingPreviewMenu() => new(T("预览问候", "Preview greetings"), Children:
    [
        new(T("圣诞节", "Christmas"), () => PreviewGreeting("圣诞节")),
        new(T("春节", "Spring Festival (Chinese)"), () => PreviewGreeting("春节")),
        new(T("深夜「你醒啦？」", "Late night: You’re awake!"), () => PreviewGreeting(null))
    ], Enabled: GreetingPreviewSpeaker() is not null);

    private void PreviewGreeting(string? holiday)
    {
        if (GreetingPreviewSpeaker() is not { } bird) return;
        CancelStories();
        bird.ClearSpeech();
        if (holiday is null) SpeakNightmare(bird, GreetingPreviewChannel);
        else
        {
            var line = ContextGreetings.CalendarPreviewLine(holiday, Language);
            bird.Speak(line, SeasonalSpeechSeconds(line), channel: GreetingPreviewChannel, wrapped: true,
                christmasGreeting: holiday == "圣诞节");
        }
    }
}
