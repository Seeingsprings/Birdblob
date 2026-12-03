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
        var rain = new WeatherReading(WeatherCondition.Rain, 12.5, true);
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
    }

    internal static string Forecast(int code) => $$"""{"current":{"temperature_2m":12.5,"weather_code":{{code}},"is_day":1 } }""";

    internal static HttpResponseMessage Json(string value) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(value, Encoding.UTF8, "application/json")
    };

    internal sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request, cancellationToken);
    }
}
