namespace Birdblob.Windows;

internal sealed partial class PreviewContext
{
    private const string WeatherEnabled = "weatherGreetings";
    private const string WeatherQuestion = "weather-question";
    private OpenMeteoWeather weatherProvider = new();
    private WeatherCache? weatherCache;
    private WeatherCache Forecast => weatherCache ??= new(weatherProvider.CurrentAsync);
    private int weatherQuestionId;
    private BirdSpriteWindow? weatherSpeaker;
    private string[]? weatherAnswer;
    private int weatherLineIndex;
    private double weatherQuietUntil, nextWeatherLine;

    private WeatherCity? SelectedWeatherCity() => SaveFile.Read(Settings, WeatherEnabled, false) ? WeatherCity.Read(Settings) : null;

    private void SetWeatherPreference(WeatherCity? city)
    {
        Settings[WeatherEnabled] = city is not null;
        if (city is null) Settings.Remove(WeatherCity.Key);
        else Settings[WeatherCity.Key] = city.ToJson();
    }

    private WeatherCity? AutomaticWeatherCity(DateTime local, DateOnly today) => local.Hour is >= 8 and < 20 &&
        clock.Elapsed.TotalSeconds >= weatherQuietUntil && !ContextGreetings.Seen(data, ContextGreetings.Kind.Weather, today)
            ? SelectedWeatherCity() : null;

    private bool TryWeatherGreeting(BirdSpriteWindow bird, DateOnly today, WeatherCity city)
    {
        var now = clock.Elapsed.TotalSeconds;
        return Forecast.Request(city, now, automatic: true).Reading is { } weather &&
            SpeakContextGreeting(bird, ContextGreetings.Kind.Weather, today, WeatherLine(city, weather));
    }

    private bool WeatherQuestionAllowed(BirdSpriteWindow bird) => !exiting && !hidden && !settingsVisible &&
        SaveFile.Read(Settings, "bubbles", true) && !bird.IsDisposed && bird.Visible && birds.Contains(bird);

    private async Task AskWeatherAsync(BirdSpriteWindow bird)
    {
        if (!WeatherQuestionAllowed(bird) || SelectedWeatherCity() is not { } city) return;
        CancelStories();
        CancelWeatherReply();
        CancelTrick(bird);
        var id = weatherQuestionId;
        weatherSpeaker = bird;
        var now = clock.Elapsed.TotalSeconds;
        weatherQuietUntil = now + 30;
        bird.ClearSpeech();
        var result = Forecast.Request(city, now, automatic: false);
        var weather = result.Reading;
        var pending = result.Pending;
        if (pending is not null)
        {
            if (!bird.Speak(T("我去看看那里的天气。", "Let me check the weather there."),
                    seconds: 9, priority: 4, channel: WeatherQuestion)) { CancelWeatherReply(); return; }
            try { await pending; }
            catch (Exception error) when (OpenMeteoWeather.IsUnavailable(error)) { }
            if (id != weatherQuestionId) return;
            if (!WeatherQuestionAllowed(bird) || city != SelectedWeatherCity())
            { CancelWeatherReply(); return; }
            weather = Forecast.Complete(clock.Elapsed.TotalSeconds);
        }
        weatherQuietUntil = clock.Elapsed.TotalSeconds + 30;
        weatherAnswer = weather?.Today is { } day
            ? WeatherDialogue.Answer(city, day, bird.Motion.Species, Language == "en")
            : [T("暂时查不到今天的天气，晚一点再问我吧。", "I can’t check today’s weather right now. Try me again later.")];
        nextWeatherLine = 0;
        AdvanceWeatherReply(clock.Elapsed.TotalSeconds);
    }

    private void AdvanceWeatherReply(double now)
    {
        if (weatherSpeaker is not { } bird) return;
        if (!WeatherQuestionAllowed(bird)) { CancelWeatherReply(); return; }
        if (weatherAnswer is not { } lines || now < nextWeatherLine) return;
        if (weatherLineIndex == lines.Length) { CancelWeatherReply(); return; }
        var line = lines[weatherLineIndex++];
        var duration = SpeechSeconds(line);
        if (bird.Speak(line, duration, priority: 4, channel: WeatherQuestion)) nextWeatherLine = now + duration;
        else CancelWeatherReply();
    }

    private void CancelWeatherReply()
    {
        weatherQuestionId++;
        if (weatherSpeaker is { IsDisposed: false } speaker && speaker.InSpeechChannel(WeatherQuestion))
            speaker.ClearSpeech();
        weatherSpeaker = null;
        weatherAnswer = null;
        weatherLineIndex = 0;
    }

    private void CancelWeatherActivity(bool clearCache = false)
    {
        CancelWeatherReply();
        if (clearCache) { weatherCache?.Clear(); weatherQuietUntil = 0; }
        else weatherCache?.CancelPending();
        ClearContextGreeting(ContextGreetings.Kind.Weather);
    }

    private string WeatherLine(WeatherCity city, WeatherReading weather)
    {
        var temperature = Math.Round(weather.Celsius).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "°C";
        var label = T($"{city.Name} {temperature}。", $"{city.Name} {temperature}。", $"{city.Name}, {temperature}. ");
        return label + (weather.Condition switch
        {
            WeatherCondition.Clear when weather.IsDay => T("天晴了，分你一点阳光。", "天晴了，分你一點陽光。", "Clear skies. A little sunshine for you."),
            WeatherCondition.Clear => T("夜空很清，想一起看会儿吗？", "夜空很清，想一起看會兒嗎？", "A clear night. Want to watch the sky with me?"),
            WeatherCondition.Cloudy => T("云多多的，像一团团羽毛。", "雲多多的，像一團團羽毛。", "Clouds like little piles of feathers."),
            WeatherCondition.Fog => T("起雾了，远处都软绵绵的。", "起霧了，遠處都軟綿綿的。", "It’s foggy. Everything in the distance looks soft."),
            WeatherCondition.Rain => T("下雨了，听雨声也挺好。", "下雨了，聽雨聲也挺好。", "It’s raining. I’ll listen to the drops with you."),
            WeatherCondition.Snow => T("下雪了，像天空掉了点绒毛。", "下雪了，像天空掉了點絨毛。", "Snow! The sky is shedding little feathers."),
            WeatherCondition.Thunder => T("有雷雨。我在这里陪你。", "有雷雨。我在這裡陪你。", "There’s thunder. I’ll sit with you."),
            _ => ""
        });
    }
}
