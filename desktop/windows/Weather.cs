using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Birdblob.Windows;

internal sealed record WeatherCity(string Name, string Region, string Country, double Latitude, double Longitude)
{
    internal const string Key = "weatherCity";
    internal string DisplayName => string.Join(" · ", new[] { Name, Region, Country }.Where(part => part.Length > 0).Distinct());

    internal static WeatherCity? Create(string name, string region, string country, double latitude, double longitude)
    {
        name = Label(name); region = Label(region); country = Label(country);
        return name.Length > 0 && latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180
            ? new(name, region, country, Math.Round(latitude, 2), Math.Round(longitude, 2)) : null;
    }

    private static string Label(string text)
    {
        text = text.Trim();
        return text.Length <= 96 && !text.Any(char.IsControl) ? text : "";
    }

    internal static WeatherCity? Read(JsonObject settings) => settings[Key] is { } city
        ? Create(SaveFile.Read(city, "name", ""), SaveFile.Read(city, "region", ""), SaveFile.Read(city, "country", ""),
            SaveFile.Read(city, "latitude", double.NaN), SaveFile.Read(city, "longitude", double.NaN)) : null;

    internal JsonObject ToJson() => new()
    {
        ["name"] = Name, ["region"] = Region, ["country"] = Country, ["latitude"] = Latitude, ["longitude"] = Longitude
    };

    public override string ToString() => DisplayName;
}

internal enum WeatherCondition { Clear, Cloudy, Fog, Rain, Snow, Thunder }
internal sealed record WeatherDay(DateOnly Date, WeatherCondition Condition, double Low, double High, double? RainChance, double? Uv,
    TimeZoneInfo? Zone, TimeSpan Offset)
{
    internal bool IsToday(DateTimeOffset utc) =>
        DateOnly.FromDateTime((Zone is null ? utc.ToOffset(Offset) : TimeZoneInfo.ConvertTime(utc, Zone)).DateTime) == Date;
}
internal sealed record WeatherReading(WeatherCondition Condition, double Celsius, bool IsDay, WeatherDay? Today = null);

internal sealed class OpenMeteoWeather(HttpClient? transport = null, TimeSpan? timeout = null)
{
    private static readonly HttpClient Shared = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(10)
    }) { MaxResponseContentBufferSize = 64 * 1024 };

    internal async Task<IReadOnlyList<WeatherCity>> SearchAsync(string name, string language, CancellationToken cancellation)
    {
        name = name.Trim();
        if (name.Length is < 2 or > 64 || name.Any(char.IsControl)) return [];
        var lang = language == "en" ? "en" : "zh";
        var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(name)}&count=8&language={lang}&format=json";
        using var json = await GetJsonAsync(url, cancellation).ConfigureAwait(false);
        if (json.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Expected a city search response.");
        if (!json.RootElement.TryGetProperty("results", out var locations)) return [];
        if (locations.ValueKind != JsonValueKind.Array) throw new JsonException("Expected a list of cities.");
        var cities = new List<WeatherCity>(8);
        foreach (var location in locations.EnumerateArray().Take(8))
            if (WeatherCity.Create(Text(location, "name"), Text(location, "admin1"), Text(location, "country"),
                    Number(location, "latitude"), Number(location, "longitude")) is { } candidate && !cities.Contains(candidate))
                cities.Add(candidate);
        return cities;
    }

    internal async Task<WeatherReading?> CurrentAsync(WeatherCity city, CancellationToken cancellation)
    {
        var coordinates = FormattableString.Invariant($"latitude={city.Latitude:F2}&longitude={city.Longitude:F2}");
        var url = $"https://api.open-meteo.com/v1/forecast?{coordinates}&current=temperature_2m,weather_code,is_day" +
            "&daily=weather_code,temperature_2m_min,temperature_2m_max,precipitation_probability_max,uv_index_max" +
            "&temperature_unit=celsius&timezone=auto&forecast_days=1";
        try
        {
            using var json = await GetJsonAsync(url, cancellation).ConfigureAwait(false);
            if (json.RootElement.ValueKind != JsonValueKind.Object || !json.RootElement.TryGetProperty("current", out var current)) return null;
            var weatherCode = Number(current, "weather_code");
            var celsius = Number(current, "temperature_2m");
            var day = Number(current, "is_day");
            if (celsius is not (>= -100 and <= 100) || day is not (0 or 1) || Map(weatherCode) is not { } condition) return null;
            return new(condition, celsius, day == 1, ReadDay(json.RootElement));
        }
        catch (Exception error) when (IsUnavailable(error)) { return null; }
    }

    private static WeatherDay? ReadDay(JsonElement root)
    {
        if (!root.TryGetProperty("daily", out var daily) ||
            First(daily, "time") is not { ValueKind: JsonValueKind.String } time ||
            !DateOnly.TryParseExact(time.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
            Map(DailyNumber("weather_code")) is not { } condition) return null;
        var low = DailyNumber("temperature_2m_min");
        var high = DailyNumber("temperature_2m_max");
        if (low is not (>= -100 and <= 100) || high is not (>= -100 and <= 100) || low > high) return null;
        var zoneId = Text(root, "timezone");
        TimeZoneInfo? zone = null;
        if (zoneId.Length is > 0 and <= 128) TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out zone);
        var offset = Number(root, "utc_offset_seconds");
        if (zone is null && offset is not (>= -50400 and <= 50400)) return null;
        var rain = DailyNumber("precipitation_probability_max");
        var uv = DailyNumber("uv_index_max");
        return new(date, condition, low, high, rain is >= 0 and <= 100 ? rain : null, uv is >= 0 and <= 30 ? uv : null,
            zone, TimeSpan.FromMinutes(offset is >= -50400 and <= 50400 ? Math.Round(offset / 60) : 0));

        double DailyNumber(string key) => NumericValue(First(daily, key));
    }

    internal static bool IsUnavailable(Exception error) => error is HttpRequestException or IOException or JsonException or OperationCanceledException;

    private async Task<JsonDocument> GetJsonAsync(string url, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(timeout ?? TimeSpan.FromSeconds(8));
        using var response = await (transport ?? Shared).GetAsync(url, deadline.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var body = await response.Content.ReadAsStreamAsync(deadline.Token).ConfigureAwait(false);
        return await JsonDocument.ParseAsync(body, cancellationToken: deadline.Token).ConfigureAwait(false);
    }

    private static string Text(JsonElement parent, string field) => parent.ValueKind == JsonValueKind.Object &&
        parent.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    private static double Number(JsonElement parent, string field) => parent.ValueKind == JsonValueKind.Object &&
        parent.TryGetProperty(field, out var value) ? NumericValue(value) : double.NaN;

    private static JsonElement First(JsonElement parent, string field) => parent.ValueKind == JsonValueKind.Object &&
        parent.TryGetProperty(field, out var list) && list.ValueKind == JsonValueKind.Array && list.GetArrayLength() > 0 ? list[0] : default;

    private static double NumericValue(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var amount) ? amount : double.NaN;

    private static WeatherCondition? Map(double code) => code switch
    {
        0 => WeatherCondition.Clear,
        1 or 2 or 3 => WeatherCondition.Cloudy,
        45 or 48 => WeatherCondition.Fog,
        51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => WeatherCondition.Rain,
        71 or 73 or 75 or 77 or 85 or 86 => WeatherCondition.Snow,
        95 or 96 or 99 => WeatherCondition.Thunder,
        _ => null
    };
}

// The desktop thread owns the cache; only the HTTP task works in the background.
internal sealed class WeatherCache(Func<WeatherCity, CancellationToken, Task<WeatherReading?>> fetch, Func<DateTimeOffset>? utcNow = null)
{
    private WeatherCity? city;
    private WeatherReading? snapshot;
    private Task<WeatherReading?>? pending;
    private CancellationTokenSource? cancellation;
    private double started, freshUntil, nextManual, nextAutomatic;

    internal (WeatherReading? Reading, Task<WeatherReading?>? Pending) Request(WeatherCity selected, double now, bool automatic)
    {
        if (selected != city) { Clear(); city = selected; }
        if (Complete(now) is { } weather) return (weather, null);
        if (pending is not null) return (null, pending);
        if (now < (automatic ? nextAutomatic : nextManual)) return default;

        started = now;
        cancellation = new();
        pending = fetch(selected, cancellation.Token);
        return (null, pending);
    }

    internal WeatherReading? Complete(double now)
    {
        if (pending is { IsCompleted: true } finished)
        {
            snapshot = finished.IsCompletedSuccessfully ? finished.GetAwaiter().GetResult() : null;
            _ = finished.Exception;
            freshUntil = started + (snapshot?.Today is null ? 60 : 1800);
            if (snapshot is null)
            {
                nextAutomatic = started + 1800;
                nextManual = started + 60;
            }
            pending = null;
            cancellation?.Dispose(); cancellation = null;
        }
        if (snapshot?.Today is { } day && !day.IsToday(utcNow?.Invoke() ?? DateTimeOffset.UtcNow)) snapshot = null;
        return now < freshUntil ? snapshot : null;
    }

    internal void CancelPending()
    {
        cancellation?.Cancel(); cancellation?.Dispose(); cancellation = null;
        pending = null;
    }

    internal void Clear()
    {
        CancelPending(); city = null; snapshot = null;
        started = freshUntil = nextManual = nextAutomatic = 0;
    }
}
