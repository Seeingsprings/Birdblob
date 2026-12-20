using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace Birdblob.Windows;

internal static class PortableUpdateTests
{
    internal static void Run(Action<bool, string> check)
    {
        const string current = "0.9.9";
        const string zip = "Birdblob-Windows-x64-v0.10.0.zip";
        static string Release(string tag, string asset, string state = "uploaded", bool draft = false, bool prerelease = false) =>
            JsonSerializer.Serialize(new
            {
                tag_name = tag, draft, prerelease, html_url = "https://example.invalid/release",
                assets = new[] { new { name = asset, state, browser_download_url = "https://example.invalid/file.zip" } }
            });

        var newer = Check(Release("v0.10.0", zip));
        check(newer is { Status: PortableUpdates.State.Available } &&
            newer.Page == "https://github.com/Seeingsprings/Birdblob/releases/tag/v0.10.0",
            "Portable updates compare versions numerically and use the Birdblob release page, not returned links.");
        var same = Check(Release("v0.9.9", ""));
        var older = Check(Release("v0.9.8", ""));
        check(same == new PortableUpdates.Result(PortableUpdates.State.Current) && older == same,
            "Current and older releases do not offer a page or downgrade.");
        check(Check(Release("v0.10.0", "Birdblob-Web-Demo.html")).Status == PortableUpdates.State.NoZip &&
            Check(Release("v0.10.0", zip, state: "new")).Status == PortableUpdates.State.NoZip,
            "An unrelated file or an unfinished upload is not a portable update.");
        check(Check(Release("v0.10.0-rc.1", zip)).Status == PortableUpdates.State.Unavailable &&
            Check(Release("v0.10.0", zip, draft: true)).Status == PortableUpdates.State.Unavailable &&
            Check(Release("v0.10.0", zip, prerelease: true)).Status == PortableUpdates.State.Unavailable,
            "Drafts, prereleases and prerelease tags are never offered to portable users.");
        foreach (var status in new[] { HttpStatusCode.Forbidden, HttpStatusCode.TooManyRequests, HttpStatusCode.NotFound, HttpStatusCode.ServiceUnavailable })
            check(Check("", status).Status == PortableUpdates.State.Unavailable, $"GitHub status {(int)status} is not reported as up to date.");
        check(Check("broken JSON").Status == PortableUpdates.State.Unavailable &&
            Check("[]").Status == PortableUpdates.State.Unavailable, "Malformed release responses do not offer an update.");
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
                    request.RequestUri?.AbsoluteUri == "https://api.github.com/repos/Seeingsprings/Birdblob/releases/latest" &&
                    request.Headers.UserAgent.ToString() == "Birdblob", "Only the public release metadata is requested.");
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
