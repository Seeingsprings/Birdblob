using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Birdblob.Windows;

internal static class PortableUpdateTests
{
    internal static void Run(Action<bool, string> check)
    {
        const string current = "0.9.9";
        static string Manifest(string version, string? sha256 = null, long bytes = 123, int schema = 2,
            object? notes = null, string? notesEn = null) =>
            JsonSerializer.Serialize(new
            {
                schema, version, bytes, sha256 = sha256 ?? new string('A', 64), url = "https://example.invalid/file.zip",
                notes, notesEn
            });

        var newer = Check(Manifest("0.10.0"));
        check(newer is { Status: PortableUpdates.State.Available, Update.Bytes: 123 } &&
            newer.Update.Page == "https://github.com/Seeingsprings/Birdblob/releases/tag/v0.10.0" &&
            newer.Update.FileName == "Birdblob-Windows-x64-v0.10.0-portable.zip",
            "Portable updates compare versions numerically and derive the official asset from the version.");
        check(newer.Update?.NotesFor("en") is null, "Notes are optional in a portable manifest.");
        var localized = Check(Manifest("0.10.0", notes: "新台词\n试落预览", notesEn: "New lines\nDrop preview")).Update;
        check(localized?.NotesFor("zh-CN") == "新台词\n试落预览" && localized.NotesFor("en") == "New lines\nDrop preview",
            "Portable checks read multiline release notes in the chosen language.");
        check(Check(Manifest("0.10.0", notes: "只有中文")).Update?.NotesFor("en") == "只有中文" &&
            Check(Manifest("0.10.0", notes: new { unexpected = "value" }, notesEn: "English only")).Update?.NotesFor("zh-CN") == "English only",
            "Absent or malformed optional notes do not block updates or language fallback.");
        var same = Check(Manifest("0.9.9"));
        var older = Check(Manifest("0.9.8"));
        check(same == new PortableUpdates.Result(PortableUpdates.State.Current) && older == same,
            "Current and older releases do not offer a page or downgrade.");
        check(Check(Manifest("0.10.0-rc.1")).Status == PortableUpdates.State.Unavailable &&
            Check(Manifest("0.10.0", "not-a-hash")).Status == PortableUpdates.State.Unavailable &&
            Check(Manifest("0.10.0", bytes: 0)).Status == PortableUpdates.State.Unavailable &&
            Check(Manifest("0.10.0", bytes: int.MaxValue)).Status == PortableUpdates.State.Unavailable &&
            Check(Manifest("0.10.0", schema: 1)).Status == PortableUpdates.State.Unavailable &&
            Check(Manifest("0.10.0", schema: 3)).Status == PortableUpdates.State.Unavailable,
            "Prereleases, invalid metadata and other manifest revisions cannot offer the wrong ZIP format.");
        foreach (var status in new[] { HttpStatusCode.Forbidden, HttpStatusCode.TooManyRequests, HttpStatusCode.NotFound, HttpStatusCode.ServiceUnavailable })
            check(Check("", status).Status == PortableUpdates.State.Unavailable, $"GitHub status {(int)status} is not reported as up to date.");
        check(Check("broken JSON").Status == PortableUpdates.State.Unavailable &&
            Check("[]").Status == PortableUpdates.State.Unavailable &&
            Check(new string(' ', 4100)).Status == PortableUpdates.State.Unavailable, "Malformed or oversized manifests do not offer an update.");
        foreach (var error in new Exception[] { new HttpRequestException("offline"), new TaskCanceledException("timeout") })
        {
            using var offline = new HttpClient(new ReleaseHandler(_ => throw error));
            check(PortableUpdates.CheckAsync(current, CancellationToken.None, offline).GetAwaiter().GetResult().Status ==
                PortableUpdates.State.Unavailable, "Offline and timeout failures do not open an update page.");
        }

        PortableUpdates.Result Check(string json, HttpStatusCode status = HttpStatusCode.OK)
        {
            var requests = 0;
            using var client = new HttpClient(new ReleaseHandler(request =>
            {
                requests++;
                check(request.Method == HttpMethod.Get &&
                    request.RequestUri?.AbsoluteUri == "https://raw.githubusercontent.com/Seeingsprings/Birdblob/main/updates/windows-portable-v2.json" &&
                    request.Headers.UserAgent.ToString() == "Birdblob", "The check uses the static manifest, not the GitHub API.");
                return new HttpResponseMessage(status) { Content = new StringContent(json) };
            }));
            var result = PortableUpdates.CheckAsync(current, CancellationToken.None, client).GetAwaiter().GetResult();
            check(requests == 1, "A manual check never requests an asset.");
            return result;
        }
    }

    private sealed class ReleaseHandler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(send(request));
        }
    }
}
