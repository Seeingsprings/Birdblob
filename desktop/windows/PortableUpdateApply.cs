using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace Birdblob.Windows;

internal static class PortableUpdateApply
{
    internal const string ApplyArg = "--portable-apply";
    internal const string ReadyOption = "portable-ready";
    private const string Prefix = ".birdblob-update-";
    private const string Worker = "worker.exe";
    private const string Candidate = "candidate.exe";
    private const string Backup = "previous.exe";
    private const string JobFile = "job.json";
    private const string Zip = "package.zip";

    private sealed record Job(string Target, int ParentId, long ParentStarted, string OriginalIdentity,
        string Version, string CandidateHash, bool English);

    internal sealed class Staged(string folder) : IDisposable
    {
        private bool handedOff;

        internal void Start(string current, PortableUpdates.Release update, bool english)
        {
            var identity = WindowsStartup.Identify(current) ?? throw new IOException("Cannot identify the running portable copy.");
            using var parent = Process.GetCurrentProcess();
            var job = new Job(Path.GetFileName(current), parent.Id, parent.StartTime.ToUniversalTime().Ticks,
                identity, update.Version.ToString(), Hash(Path.Combine(folder, Candidate)), english);
            File.WriteAllText(Path.Combine(folder, JobFile), JsonSerializer.Serialize(job));
            using var worker = Process.Start(StartInfo(Path.Combine(folder, Worker), ApplyArg)) ??
                throw new IOException("Could not start the update helper.");
            handedOff = true;
        }

        public void Dispose()
        {
            if (!handedOff) Cleanup(folder);
        }
    }

    internal static async Task<Staged> StageAsync(string current, PortableUpdates.Release update,
        IProgress<int>? progress, CancellationToken token)
    {
        if (!Path.IsPathFullyQualified(current) || PortableUpdates.ExecutableVersion(current) is not { } version ||
            version != PortableUpdates.StableVersion(WindowsUpdates.BuildVersion) || update.Version <= version)
            throw new InvalidDataException("This executable cannot apply the requested portable update.");
        var folder = StageFolder(current, Guid.NewGuid().ToString("N"));
        var staged = new Staged(folder);
        try
        {
            Directory.CreateDirectory(folder);
            await PortableUpdates.FetchExecutableAsync(update, Path.Combine(folder, Zip), Path.Combine(folder, Candidate),
                progress, token).ConfigureAwait(false);
            File.Delete(Path.Combine(folder, Zip));
            token.ThrowIfCancellationRequested();
            File.Copy(current, Path.Combine(folder, Worker));
            token.ThrowIfCancellationRequested();
            return staged;
        }
        catch
        {
            staged.Dispose();
            throw;
        }
    }

    internal static int RunWorker()
    {
        var worker = Environment.ProcessPath!;
        var folder = Path.GetDirectoryName(worker)!;
        var name = Path.GetFileName(folder);
        if (!Path.GetFileName(worker).Equals(Worker, StringComparison.OrdinalIgnoreCase) ||
            !name.StartsWith(Prefix, StringComparison.Ordinal) ||
            !Guid.TryParseExact(name[Prefix.Length..], "N", out var token)) return 1;
        var id = token.ToString("N");
        Job? job = null;
        string? target = null;
        var candidate = Path.Combine(folder, Candidate);
        var backup = Path.Combine(folder, Backup);
        Process? restarted = null;
        var replaced = false;
        var parentExited = false;
        var replaceAttempted = false;
        try
        {
            job = JsonSerializer.Deserialize<Job>(File.ReadAllText(Path.Combine(folder, JobFile)));
            if (job is null || job.Target != Path.GetFileName(job.Target) ||
                !job.Target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                job.Target.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                !PortableUpdates.IsDigest(job.CandidateHash) ||
                PortableUpdates.StableVersion(job.Version) is not { } version)
                throw new InvalidDataException("Invalid portable update transaction.");
            target = Path.Combine(Path.GetDirectoryName(folder)!, job.Target);
            WaitForParent(target, job);
            parentExited = true;
            if (WindowsStartup.Identify(target) != job.OriginalIdentity ||
                PortableUpdates.ExecutableVersion(candidate) != version || Hash(candidate) != job.CandidateHash)
                throw new InvalidDataException("The staged or original application changed.");
            using var ready = CreateEvent(id, "Ready");
            using var commit = CreateEvent(id, "Commit");
            replaceAttempted = true;
            File.Replace(candidate, target, backup, ignoreMetadataErrors: false);
            replaced = true;
            restarted = Process.Start(StartInfo(target, $"--{ReadyOption}={id}", "--restart-wait")) ??
                throw new IOException("Could not start the updated application.");
            var deadline = Stopwatch.StartNew();
            while (!ready.WaitOne(100))
                if (restarted.HasExited || deadline.Elapsed >= TimeSpan.FromSeconds(30))
                    throw new IOException("The updated application did not start in time.");
            if (restarted.HasExited) throw new IOException("The updated application exited before it was ready.");
            RefreshStartup(target, job.OriginalIdentity);
            commit.Set();
            ReportQa("updated", target);
            return 0;
        }
        catch (Exception error) when (PortableUpdates.IsFailure(error) || error is InvalidOperationException)
        {
            Trace.WriteLine(error);
            var restored = !replaceAttempted;
            if (parentExited && target is not null && job is not null)
            {
                try
                {
                    if (restarted is { HasExited: false })
                    {
                        restarted.Kill();
                        if (!restarted.WaitForExit(5000)) throw new IOException("Could not stop the failed application.");
                    }
                    if (File.Exists(backup))
                    {
                        if (File.Exists(target)) File.Replace(backup, target, null);
                        else File.Move(backup, target);
                        restored = true;
                    }
                    else if (!replaced && WindowsStartup.Identify(target) == job.OriginalIdentity)
                        restored = true;
                    else if (!File.Exists(target))
                    {
                        File.Copy(worker, target);
                        restored = true;
                    }
                    if (restored)
                    {
                        RefreshStartup(target, job.OriginalIdentity);
                        using var original = Process.Start(StartInfo(target, "--restart-wait"));
                    }
                }
                catch (Exception rollback) when (PortableUpdates.IsFailure(rollback) || rollback is InvalidOperationException)
                {
                    Trace.WriteLine(rollback);
                    restored = false;
                }
            }
            ReportQa(restored ? "rolled-back" : "recovery-needed", target);
            ShowFailure(job?.English ?? false, restored, File.Exists(backup) ? backup : worker);
            return 1;
        }
        finally { restarted?.Dispose(); }
    }

    private static void WaitForParent(string target, Job job)
    {
        Process parent;
        try { parent = Process.GetProcessById(job.ParentId); }
        catch (ArgumentException) { return; }
        using (parent)
        {
            if (!parent.HasExited && parent.StartTime.ToUniversalTime().Ticks == job.ParentStarted)
            {
                if (!string.Equals(parent.MainModule?.FileName, target, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("The running application does not match the portable update.");
                if (!parent.WaitForExit(30000)) throw new IOException("The previous version did not close.");
            }
        }
    }

    internal sealed class Restart(string id, string current) : IDisposable
    {
        private readonly EventWaitHandle ready = EventWaitHandle.OpenExisting(EventName(id, "Ready"));
        private readonly EventWaitHandle commit = EventWaitHandle.OpenExisting(EventName(id, "Commit"));

        internal void OnIdle(SaveFile save)
        {
            Application.Idle += Complete;
            void Complete(object? sender, EventArgs args)
            {
                Application.Idle -= Complete;
                ready.Set();
                if (!commit.WaitOne(TimeSpan.FromSeconds(35))) throw new IOException("The update was not committed.");
                save.AllowWrites();
                var folder = StageFolder(current, id);
                _ = Task.Run(async () =>
                {
                    // The worker's image remains locked until the handoff process exits.
                    for (var i = 0; i < 20; i++)
                    {
                        if (Cleanup(folder)) return;
                        await Task.Delay(500).ConfigureAwait(false);
                    }
                });
            }
        }

        public void Dispose() { ready.Dispose(); commit.Dispose(); }
    }

    private static void RefreshStartup(string target, string oldIdentity)
    {
        try
        {
            var startup = WindowsStartup.ForCurrentUser();
            var previous = new WindowsStartup.Target(target, false, oldIdentity);
            if (startup is not null && WindowsStartup.Same(startup.Read(), previous) &&
                WindowsStartup.Identify(target) is { } identity && identity != oldIdentity)
                startup.TryChange(previous, new(target, false, identity));
        }
        catch (Exception error) when (WindowsStartup.IsStorageError(error)) { Trace.WriteLine(error); }
    }

    private static ProcessStartInfo StartInfo(string executable, params string[] args)
    {
        var start = new ProcessStartInfo(executable) { WorkingDirectory = Path.GetDirectoryName(executable)! };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        return start;
    }

    private static EventWaitHandle CreateEvent(string id, string kind)
    {
        var handle = new EventWaitHandle(false, EventResetMode.ManualReset, EventName(id, kind), out var created);
        if (created) return handle;
        handle.Dispose();
        throw new IOException("An update transaction event already exists.");
    }

    private static string EventName(string id, string kind) => $@"Local\Birdblob.PortableUpdate.{id}.{kind}";
    private static string StageFolder(string executable, string id) => Path.Combine(Path.GetDirectoryName(executable)!, Prefix + id);
    private static string Hash(string path)
    {
        using var file = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(file));
    }

    private static bool Cleanup(string folder)
    {
        var success = true;
        foreach (var file in new[] { Zip, Candidate, JobFile, Backup, Worker })
        {
            try { File.Delete(Path.Combine(folder, file)); }
            catch (Exception error) when (WindowsStartup.IsStorageError(error)) { success = false; }
        }
        if (!success) return false;
        try { Directory.Delete(folder); return true; }
        catch (DirectoryNotFoundException) { return true; }
        catch (Exception error) when (WindowsStartup.IsStorageError(error)) { return false; }
    }

    private static void ShowFailure(bool english, bool restored, string recovery)
    {
#if BIRDBLOB_UPDATE_QA
        if (Environment.GetEnvironmentVariable("BIRDBLOB_PORTABLE_QA_REPORT") is not null) return;
#endif
        var message = restored
            ? english ? "The portable update failed. Your previous version was kept." : "便携版更新失败，已保留原版本。"
            : english ? $"The update failed. Your previous copy is available here:\n{recovery}"
                : $"更新失败。原版本仍保存在这里：\n{recovery}";
        MessageBox.Show(message, "Birdblob", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    internal static void ReportQa(string status, string? target = null)
    {
#if BIRDBLOB_UPDATE_QA
        if (Environment.GetEnvironmentVariable("BIRDBLOB_PORTABLE_QA_REPORT") is not { } report) return;
        try { File.WriteAllText(report, JsonSerializer.Serialize(new { status, target })); }
        catch (Exception error) when (WindowsStartup.IsStorageError(error)) { Trace.WriteLine(error); }
#endif
    }
}
