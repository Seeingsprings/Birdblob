using System.Net;
using System.Text;

namespace Birdblob.Windows;

internal static class WeatherTests
{
    internal const string CityResults = """
        {"results":[
          {"name":"Springfield","admin1":"Missouri","country":"United States","latitude":37.21533,"longitude":-93.29824},
          {"name":"Springfield","admin1":"Illinois","country":"United States","latitude":39.80172,"longitude":-89.64371},
          {"name":"invalid","latitude":100,"longitude":0}]}
        """;

    internal static void Run(Action<bool, string> check)
    {
        string? url = null;
        var code = 0;
        using var http = new HttpClient(new Handler((request, _) =>
        {
            url = request.RequestUri!.AbsoluteUri;
            return Task.FromResult(Json(request.RequestUri.Host.StartsWith("geocoding", StringComparison.Ordinal) ? CityResults : Forecast(code)));
        }));
        var provider = new OpenMeteoWeather(http);
        var cities = provider.SearchAsync("北 京&", "zh-CN", default).GetAwaiter().GetResult();
        check(cities.Count == 2 && cities[0].DisplayName.Contains("Missouri") && cities[1].DisplayName.Contains("Illinois") &&
            cities[1].Latitude == 39.80 && url?.Contains("name=%E5%8C%97%20%E4%BA%AC%26&") == true,
            "City search is escaped, disambiguates duplicates and drops invalid coordinates.");
        var city = cities[1];
        foreach (var (value, condition) in new (int, WeatherCondition?)[]
            { (0, WeatherCondition.Clear), (3, WeatherCondition.Cloudy), (48, WeatherCondition.Fog),
              (63, WeatherCondition.Rain), (77, WeatherCondition.Snow), (96, WeatherCondition.Thunder), (127, null) })
        {
            code = value;
            var forecast = provider.CurrentAsync(city, default).GetAwaiter().GetResult();
            check(forecast?.Condition == condition && (forecast is null || forecast is { Celsius: 12.5, IsDay: true }),
                $"Only a valid current weather code and temperature are presented ({code}).");
        }
        check(url?.Contains("latitude=39.80&longitude=-89.64&") == true && !url.Contains(city.Name),
            "Weather requests send the chosen city's rounded center, without its name or profile data.");
        check(url?.Contains("precipitation_probability_max,uv_index_max") == true && url.Contains("timezone=auto"),
            "Today's local forecast, rain probability and UV share the same request as current weather.");
        using (var partialHttp = new HttpClient(new Handler((_, _) => Task.FromResult(Json(
            """{"current":{"temperature_2m":12,"weather_code":0,"is_day":1},"daily":{"time":["2026-12-04"]}}""")))))
        {
            var partial = new OpenMeteoWeather(partialHttp).CurrentAsync(city, default).GetAwaiter().GetResult();
            check(partial is { Condition: WeatherCondition.Clear, Today: null },
                "Missing daily data does not invent a forecast, but leaves the current condition usable.");
        }

        using var slowHttp = new HttpClient(new Handler(async (_, token) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token).ConfigureAwait(false);
            return Json(Forecast(63));
        }));
        var slow = new OpenMeteoWeather(slowHttp, TimeSpan.FromMilliseconds(40));
        check(slow.CurrentAsync(city, default).GetAwaiter().GetResult() is null, "Timed-out weather does not return an old condition.");
        using var badHttp = new HttpClient(new Handler((_, _) => Task.FromResult(Json("{"))));
        check(new OpenMeteoWeather(badHttp).CurrentAsync(city, default).GetAwaiter().GetResult() is null,
            "A malformed weather payload does not reach the bubble renderer.");

        var replies = new List<(CancellationToken Token, TaskCompletionSource<WeatherReading?> Source)>();
        var cache = new WeatherCache((_, token) =>
        {
            var reply = new TaskCompletionSource<WeatherReading?>(TaskCreationOptions.RunContinuationsAsynchronously);
            replies.Add((token, reply));
            return reply.Task;
        });
        var original = cache.Request(city, 0, automatic: true).Pending;
        check(original is not null && ReferenceEquals(original, cache.Request(city, 1, automatic: false).Pending) && replies.Count == 1,
            "Manual and automatic weather requests for one city coalesce.");
        var day = new WeatherDay(DateOnly.FromDateTime(DateTime.UtcNow), WeatherCondition.Rain, 9, 15, 65, 4, TimeZoneInfo.Utc, TimeSpan.Zero);
        var rain = new WeatherReading(WeatherCondition.Rain, 12.5, true, day);
        replies[0].Source.SetResult(rain);
        check(cache.Request(city, 1799, automatic: false).Reading == rain && replies.Count == 1,
            "The weather remains usable while fresh.");
        check(cache.Request(city, 1800, automatic: false).Reading is null && replies.Count == 2,
            "Thirty-minute-old weather is replaced, never displayed as current.");
        var oldToken = replies[1].Token;
        cache.Request(cities[0], 1801, automatic: false);
        check(oldToken.IsCancellationRequested && replies.Count == 3, "Changing city cancels the previous city's request.");
        replies[2].Source.SetResult(null);
        cache.Request(cities[0], 1802, automatic: true);
        cache.Request(cities[0], 1860, automatic: false);
        check(replies.Count == 3 && cache.Request(cities[0], 1861, automatic: false).Pending is not null && replies.Count == 4,
            "Failures back off automatic checks and also prevent rapid manual retries.");
        cache.Clear();
        check(replies[^1].Token.IsCancellationRequested && cache.Complete(1862) is null, "Clearing weather cancels the request and forgets all readings.");

        var utc = new DateTimeOffset(2026, 12, 4, 15, 59, 40, TimeSpan.Zero);
        var shanghaiDay = day with { Date = new(2026, 12, 4), Zone = null, Offset = TimeSpan.FromHours(8) };
        var rollover = new WeatherCache((_, _) => Task.FromResult<WeatherReading?>(rain with { Today = shanghaiDay }), () => utc);
        rollover.Request(city, 0, automatic: false);
        check(rollover.Complete(10)?.Today == shanghaiDay, "The chosen city's local date is used before midnight.");
        utc = utc.AddSeconds(20);
        check(rollover.Complete(20) is null && rollover.Request(city, 20, automatic: false).Pending is not null,
            "The selected city's midnight invalidates a forecast even within thirty minutes.");

        var reactions = SaveFile.Species.Select(species => WeatherDialogue.Answer(city, day, species, english: false)).ToArray();
        check(reactions.All(lines => lines.Length == 3 && lines[0].Contains("最高15°C") && lines[1].Contains("带把伞") &&
            lines[1].Contains("防晒")) && reactions.Select(lines => lines[2]).Distinct().Count() == SaveFile.Species.Length,
            "All five species share the forecast and advice but give distinct opinions.");
        var unmeasured = WeatherDialogue.Answer(city, day with { Condition = WeatherCondition.Cloudy, RainChance = null, Uv = null }, "heron", english: true);
        check(unmeasured[1].Contains("missing") && !unmeasured[1].Contains("umbrella") && !unmeasured[1].Contains("sun protection"),
            "Missing rain and UV data are not treated as safe or estimated.");
    }

    internal static string Forecast(int code) =>
        $$"""
        {"timezone":"Etc/UTC","utc_offset_seconds":0,"current":{"temperature_2m":12.5,"weather_code":{{code}},"is_day":1},
          "daily":{"time":["{{DateTime.UtcNow:yyyy-MM-dd}}"],"weather_code":[{{code}}],"temperature_2m_min":[9],
          "temperature_2m_max":[15],"precipitation_probability_max":[65],"uv_index_max":[4]}
        }
        """;

    internal static HttpResponseMessage Json(string value) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(value, Encoding.UTF8, "application/json")
    };

    internal sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request, cancellationToken);
    }
}
