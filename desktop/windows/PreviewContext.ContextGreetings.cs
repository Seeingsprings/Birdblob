namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private Func<DateTime>? localClock;
    private Func<bool> recentDesktopActivity = DesktopActivity.HasRecentInput;
    private double nextDesktopActivityProbe;

    private bool TryContextGreeting(DateTime local)
    {
        var calendarEnabled = SaveFile.Read(Settings, ContextGreetings.CalendarEnabled, false);
        var nightEnabled = SaveFile.Read(Settings, ContextGreetings.NightEnabled, false);
        var today = DateOnly.FromDateTime(local);
        var weatherCity = AutomaticWeatherCity(local, today);
        if (!calendarEnabled && !nightEnabled && weatherCity is null) return false;
        if (measurementMode || returnPending || motions.Any(AwaitsFirstMeeting) || birds.Any(b => b.Speaking)) return false;
        var speaker = birds.Where(b => CompanyAvailable(b.Motion) && !items.IsBusy(b.Motion))
            .OrderBy(b => (Array.IndexOf(SaveFile.Species, b.Motion.Species) + today.DayNumber) % SaveFile.Species.Length)
            .FirstOrDefault();
        if (speaker is null) return false;

        if (nightEnabled && ContextGreetings.NightOf(local) is { } night &&
            !ContextGreetings.Seen(data, ContextGreetings.Kind.Night, night) && activeTime >= nextDesktopActivityProbe)
        {
            nextDesktopActivityProbe = activeTime + 15;
            if (recentDesktopActivity())
                return SpeakContextGreeting(speaker, ContextGreetings.Kind.Night, night, T(
                    "还没睡呀？有心事的话，我陪你一会儿。", "還沒睡呀？有心事的話，我陪你一會兒。",
                    "Still awake? If something’s on your mind, I can sit with you."));
        }

        if (calendarEnabled && local.Hour is >= 7 and < 23 &&
            !ContextGreetings.Seen(data, ContextGreetings.Kind.Calendar, today))
        {
            if (calendarCheckedDay != today || calendarCheckedLanguage != Language)
            {
                calendarCheckedDay = today;
                calendarCheckedLanguage = Language;
                cachedCalendarLine = ContextGreetings.CalendarLine(local, Language);
            }
            if (cachedCalendarLine is { } line) return SpeakContextGreeting(speaker, ContextGreetings.Kind.Calendar, today, line);
        }
        return weatherCity is not null && TryWeatherGreeting(speaker, today, weatherCity);
    }

    private DateOnly calendarCheckedDay;
    private string? calendarCheckedLanguage, cachedCalendarLine;

    private bool SpeakContextGreeting(BirdSpriteWindow speaker, ContextGreetings.Kind kind, DateOnly date, string line) =>
        speaker.Speak(line, SpeechSeconds(line), priority: 0, id: ContextGreetings.Token(kind, date), channel: ContextGreetings.Channel(kind));

    private void ClearContextGreeting(ContextGreetings.Kind kind)
    {
        foreach (var bird in birds)
            if (bird.InSpeechChannel(ContextGreetings.Channel(kind))) bird.ClearSpeech();
    }
}
