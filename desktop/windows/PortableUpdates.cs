using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace Birdblob.Windows;

internal static class PortableUpdates
{
    private const string UpdatePayloadName = "Birdblob.exe";
    internal const string ReleasesPage = "https://github.com/Seeingsprings/Birdblob/releases";
    // The v1 feed stays on the last release that shipped a legacy ZIP.
    private const string ManifestFile = "windows-portable-v2.json";
    private const string Manifest = "https://raw.githubusercontent.com/Seeingsprings/Birdblob/main/updates/" + ManifestFile;
    private const int ManifestLimit = 4096;
    private const long PackageLimit = 256L * 1024 * 1024;
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = Timeout.InfiniteTimeSpan
    };

    internal enum State { Current, Available, Unavailable }
    internal sealed record Release(Version Version, long Bytes, string Sha256, string? Notes = null, string? NotesEn = null)
    {
        internal string FileName => $"Birdblob-Windows-x64-v{Version}-portable.zip";
        internal string Page => WindowsUpdates.ReleasePage(Version.ToString());
        internal string? NotesFor(string language)
        {
            var (preferred, fallback) = language == "en" ? (NotesEn, Notes) : (Notes, NotesEn);
            return string.IsNullOrWhiteSpace(preferred) ? fallback : preferred;
        }
    }
    internal readonly record struct Result(State Status, Release? Update = null);

    internal static Version? StableVersion(string text) =>
        Version.TryParse(text, out var version) && version.Build >= 0 && version.Revision < 0 && version.ToString(3) == text
            ? version : null;

    internal static async Task<Result> CheckAsync(string buildVersion, CancellationToken token, HttpClient? client = null)
    {
        if (StableVersion(buildVersion) is not { } current) return new(State.Unavailable);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            using var response = await GetAsync(new Uri(Endpoint(ManifestFile, Manifest)),
                isZip: false, client ?? Client, timeout.Token).ConfigureAwait(false);
            using var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            return await ReadManifestAsync(stream, current, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (IsFailure(error) ||
            error is OperationCanceledException && !token.IsCancellationRequested)
        {
            Trace.WriteLine(error);
            return new(State.Unavailable);
        }
    }

    internal static async Task<Result> ReadManifestAsync(Stream stream, Version current, CancellationToken token)
    {
        var buffer = new byte[ManifestLimit + 1];
        var size = await stream.ReadAtLeastAsync(buffer, buffer.Length, false, token).ConfigureAwait(false);
        if (size > ManifestLimit) return new(State.Unavailable);
        using var json = JsonDocument.Parse(buffer.AsMemory(0, size));
        var root = json.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("schema", out var schema) || schema.ValueKind != JsonValueKind.Number ||
            !schema.TryGetInt32(out var format) || format != 2 ||
            ReadString(root, "version") is not { } versionText || StableVersion(versionText) is not { } version ||
            !root.TryGetProperty("bytes", out var bytes) || bytes.ValueKind != JsonValueKind.Number ||
            !bytes.TryGetInt64(out var length) || length is <= 0 or > PackageLimit ||
            !IsDigest(ReadString(root, "sha256"))) return new(State.Unavailable);
        return version <= current ? new(State.Current) :
            new(State.Available, new(version, length, ReadString(root, "sha256")!,
                ReadString(root, "notes"), ReadString(root, "notesEn")));
    }

    internal static async Task FetchExecutableAsync(Release update, string zipPath, string executablePath,
        IProgress<int>? progress, CancellationToken token, HttpClient? client = null)
    {
        if (update.Bytes is <= 0 or > PackageLimit || !IsDigest(update.Sha256))
            throw new InvalidDataException("Invalid portable release metadata.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(10));
        var cancel = timeout.Token;
        var source = Endpoint(update.FileName, $"{ReleasesPage}/download/v{update.Version}/{update.FileName}");
        try
        {
            using var response = await GetAsync(new(source), isZip: true, client ?? Client, cancel).ConfigureAwait(false);
            if (response.Content.Headers.ContentLength is { } size && size != update.Bytes)
                throw new InvalidDataException("The portable archive length did not match the manifest.");
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var remote = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false))
            await using (var file = new FileStream(zipPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 0x10000, true))
            {
                await CopyAsync(remote, file, update.Bytes, hash, progress, cancel).ConfigureAwait(false);
            }
            if (!update.Sha256.Equals(Convert.ToHexString(hash.GetHashAndReset()), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The portable archive checksum did not match the manifest.");
            using var zip = ZipFile.OpenRead(zipPath);
            // Only replace the single-file app. Never extract arbitrary paths from a ZIP.
            var executables = zip.Entries.Where(x => x.FullName is UpdatePayloadName or "./" + UpdatePayloadName).ToArray();
            if (executables.Length != 1 || executables[0].Length is <= 0 or > PackageLimit)
                throw new InvalidDataException("The portable archive does not contain exactly one application.");
            await using var payload = executables[0].Open();
            await using (var output = new FileStream(executablePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 0x10000, true))
            {
                await CopyAsync(payload, output, executables[0].Length, null, null, cancel).ConfigureAwait(false);
                output.Flush(flushToDisk: true);
            }
            if (ExecutableVersion(executablePath) != update.Version)
                throw new InvalidDataException("The executable version did not match the manifest.");
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new IOException("The portable update download timed out.");
        }
    }

    internal static Version? ExecutableVersion(string path) =>
        StableVersion((FileVersionInfo.GetVersionInfo(path).ProductVersion ?? "").Split('+')[0]);

    private static async Task CopyAsync(Stream from, Stream to, long bytes, IncrementalHash? hash,
        IProgress<int>? progress, CancellationToken token)
    {
        var buffer = new byte[0x10000];
        long total = 0;
        var lastPercent = -1;
        while (await from.ReadAsync(buffer, token).ConfigureAwait(false) is var count && count != 0)
        {
            total += count;
            if (total > bytes) throw new InvalidDataException("The portable download exceeded its expected length.");
            hash?.AppendData(buffer, 0, count);
            await to.WriteAsync(buffer.AsMemory(0, count), token).ConfigureAwait(false);
            var percent = (int)(100 * total / bytes);
            if (percent != lastPercent) progress?.Report(lastPercent = percent);
        }
        if (total != bytes) throw new InvalidDataException("The portable download was incomplete.");
    }

    private static async Task<HttpResponseMessage> GetAsync(Uri address, bool isZip, HttpClient client, CancellationToken token)
    {
        for (var hops = 0; hops <= 4; hops++)
        {
            if (!Trusted(address, isZip)) throw new InvalidDataException("Unexpected portable update server.");
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            request.Headers.UserAgent.ParseAdd("Birdblob");
            if (!isZip) request.Headers.CacheControl = new() { NoCache = true };
            var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (response.IsSuccessStatusCode) return response;
            using (response)
            {
                if (!isZip || response.StatusCode is not (HttpStatusCode.Moved or HttpStatusCode.Found or
                    HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect) ||
                    response.Headers.Location is not { } redirect)
                    response.EnsureSuccessStatusCode();
                else address = new(address, redirect);
            }
        }
        throw new HttpRequestException("Too many portable download redirects.");
    }

    private static bool Trusted(Uri address, bool isZip)
    {
#if BIRDBLOB_UPDATE_QA
        if (address.Scheme == "http" && address.Host == "127.0.0.1" && address.UserInfo.Length == 0) return true;
#endif
        return address.Scheme == "https" && address.IsDefaultPort && address.UserInfo.Length == 0 &&
            (isZip ? address.Host is "github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com"
                : address.Host == "raw.githubusercontent.com");
    }

    private static string Endpoint(string file, string online)
    {
#if BIRDBLOB_UPDATE_QA
        if (Environment.GetEnvironmentVariable("BIRDBLOB_PORTABLE_QA_URL") is { } root &&
            Uri.TryCreate(root, UriKind.Absolute, out var local) && local.Scheme == "http" && local.Host == "127.0.0.1")
            return new Uri(local, file).AbsoluteUri;
#endif
        return online;
    }

    internal static bool IsFailure(Exception error) => WindowsStartup.IsStorageError(error) ||
        error is InvalidDataException or HttpRequestException or JsonException or System.ComponentModel.Win32Exception;

    internal static bool IsDigest(string? text) => text is { Length: 64 } && text.All(Uri.IsHexDigit);

    private static string? ReadString(JsonElement value, string key) =>
        value.TryGetProperty(key, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : null;
}
