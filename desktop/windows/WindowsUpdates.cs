using System.Reflection;
using Velopack;
using Velopack.Exceptions;
using Velopack.Sources;

namespace Birdblob.Windows;

internal sealed class WindowsUpdates
{
    private const string Repository = "https://github.com/Seeingsprings/Birdblob";
    private const string Channel = "win-x64";
#if BIRDBLOB_UPDATE_QA
    private const string PackageId = "Birdblob.UpdateQA";
    internal static string TestPath(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } path &&
        Path.IsPathFullyQualified(path) ? path : throw new InvalidOperationException("Missing local QA path: " + key);
#else
    private const string PackageId = "Birdblob";
#endif
    private readonly PackageManager manager;

    private WindowsUpdates(PackageManager manager) => this.manager = manager;

    private sealed class PackageManager(IUpdateSource source) : UpdateManager(source, new UpdateOptions
    {
        ExplicitChannel = WindowsUpdates.Channel,
        AllowVersionDowngrade = false,
        MaximumDeltasBeforeFallback = 0
    })
    {
        internal async Task VerifyReadyPackageAsync(VelopackAsset target)
        {
            // Velopack skips rechecking an already downloaded package. Recheck it when the user retries.
            try { await VerifyPackageChecksumAsync(target).ConfigureAwait(false); }
            catch (ChecksumFailedException)
            {
                File.Delete(Path.Combine(Locator.PackagesDir!, target.FileName));
                throw;
            }
        }
    }

    internal static string BuildVersion => typeof(WindowsUpdates).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "—";

    internal static WindowsUpdates? Open()
    {
#if BIRDBLOB_UPDATE_QA
        var source = new SimpleFileSource(new DirectoryInfo(TestPath("BIRDBLOB_UPDATE_QA_FEED")));
#else
        var source = new GithubSource(Repository, accessToken: null, prerelease: false);
#endif
        var manager = new PackageManager(source);
        return manager.IsInstalled && !manager.IsPortable && manager.AppId == PackageId &&
            manager.CurrentVersion is { IsPrerelease: false }
            ? new WindowsUpdates(manager) : null;
    }

    internal string Version => manager.CurrentVersion!.ToString();

    internal async Task<UpdateInfo?> CheckAsync()
    {
        var update = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
        if (update is null) return null;
        var target = update.TargetFullRelease;
        if (target.Version.IsPrerelease || target.Version <= manager.CurrentVersion!) return null;
        if (target.PackageId != PackageId || target.SHA256 is not { Length: 64 } ||
            !target.SHA256.All(Uri.IsHexDigit) || target.FileName != $"{PackageId}-{target.Version}-{Channel}-full.nupkg")
            throw new InvalidDataException("Invalid Birdblob update package.");
        return update;
    }

    internal async Task DownloadAsync(UpdateInfo update, Action<int> progress, CancellationToken token)
    {
        await manager.DownloadUpdatesAsync(update, progress, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        await manager.VerifyReadyPackageAsync(update.TargetFullRelease).ConfigureAwait(false);
    }

    internal bool ApplyAfterSave(UpdateInfo update, Func<bool> save, string[]? restartArgs = null)
    {
        if (!save()) return false;
        manager.WaitExitThenApplyUpdates(update.TargetFullRelease, silent: false, restart: true, restartArgs: restartArgs);
        return true;
    }

    internal static bool AutoCheckDue(DateTimeOffset now, long lastUtcTicks) =>
        lastUtcTicks <= 0 || lastUtcTicks > now.UtcTicks || now.UtcTicks - lastUtcTicks >= TimeSpan.TicksPerDay;

    internal static string ReleasePage(string version) => Repository + "/releases/tag/v" + Uri.EscapeDataString(version);
}
