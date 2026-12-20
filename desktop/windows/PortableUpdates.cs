using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace Birdblob.Windows;

internal static class PortableUpdates
{
    private const string LatestRelease = "https://api.github.com/repos/Seeingsprings/Birdblob/releases/latest";
    internal const string ReleasesPage = "https://github.com/Seeingsprings/Birdblob/releases";
    private static readonly HttpClient Client = CreateClient();

    internal enum State { Current, Available, NoZip, Unavailable }
    internal readonly record struct Result(State Status, Version? Latest = null)
    {
        internal string? Page => Latest is null ? null : WindowsUpdates.ReleasePage(Latest.ToString());
    }

    internal static bool IsStableVersion(string version) => StableVersion(version) is not null;

    internal static async Task<Result> CheckAsync(string buildVersion, CancellationToken cancellationToken, HttpClient? client = null)
    {
        if (StableVersion(buildVersion) is not { } current) return new(State.Unavailable);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestRelease);
            request.Headers.UserAgent.ParseAdd("Birdblob");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await (client ?? Client).SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return new(State.Unavailable);
            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken).ConfigureAwait(false);
            var release = document.RootElement;
            var tag = ReadString(release, "tag_name");
            if (tag is null || !tag.StartsWith('v') || StableVersion(tag[1..]) is not { } latest ||
                !release.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False ||
                !release.TryGetProperty("prerelease", out var prerelease) || prerelease.ValueKind != JsonValueKind.False)
                return new(State.Unavailable);
            if (latest <= current) return new(State.Current);
            if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                return new(State.Unavailable);

            var zip = $"Birdblob-Windows-x64-v{latest}.zip";
            var available = assets.EnumerateArray().Any(asset =>
                ReadString(asset, "name") == zip && ReadString(asset, "state") == "uploaded");
            return new(available ? State.Available : State.NoZip, latest);
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException ||
            error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            Trace.WriteLine(error);
            return new(State.Unavailable);
        }
    }

    private static Version? StableVersion(string text) =>
        Version.TryParse(text, out var version) && version.Build >= 0 && version.Revision < 0 && version.ToString(3) == text
            ? version : null;

    private static string? ReadString(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var field) &&
        field.ValueKind == JsonValueKind.String ? field.GetString() : null;

    private static HttpClient CreateClient() => new()
    {
        Timeout = TimeSpan.FromSeconds(8),
        MaxResponseContentBufferSize = 1024 * 1024
    };
}
