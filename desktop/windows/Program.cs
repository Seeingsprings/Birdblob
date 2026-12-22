using System.Security.Cryptography;
using System.Text;

namespace Birdblob.Windows;

internal static class Program
{
#if SPARROW_PREVIEW
    internal const bool SparrowPreview = true;
#else
    internal const bool SparrowPreview = false;
#endif
#if BIRDBLOB_LOCAL_PREVIEW
    internal static bool LocalPreview => true;
#else
    internal static bool LocalPreview => false;
#endif

    internal static string ProfileDirectory(string? diagnostics) => diagnostics is not null
        ? Path.Combine(diagnostics, "profile")
        : LocalPreview ? Path.Combine(AppContext.BaseDirectory, "Birdblob-Test-Data", "profile")
        : SparrowPreview ? Path.Combine(AppContext.BaseDirectory, "profile")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Birdblob Native");

    [STAThread]
    private static int Main(string[] args)
    {
        var diagnostics = args.Select(a => Value(a, "diagnostics-dir")).FirstOrDefault(a => a is not null);
        var ready = args.Select(a => Value(a, PortableUpdateApply.ReadyOption)).FirstOrDefault(a => a is not null);
        try
        {
#if BIRDBLOB_STARTUP_LOGIN_QA
            if (!StartupLoginQa.IsTestAccount) return 1;
#endif
            if (args.Contains(PortableUpdateApply.ApplyArg))
                return !SparrowPreview && !LocalPreview && diagnostics is null ? PortableUpdateApply.RunWorker() : 1;
            if (ready is not null && !Guid.TryParseExact(ready, "N", out _)) return 1;
#if BIRDBLOB_UPDATE_QA
            if (ready is not null && Environment.GetEnvironmentVariable("BIRDBLOB_PORTABLE_QA_FAIL_RESTART") == "1")
                return 1;
#endif
            using var restart = ready is null ? null : new PortableUpdateApply.Restart(ready, Environment.ProcessPath!);
            if (diagnostics is not null) { diagnostics = Path.GetFullPath(diagnostics); Directory.CreateDirectory(diagnostics); }
            if (diagnostics is null && !SparrowPreview && !LocalPreview)
            {
                var startup = WindowsStartup.ForCurrentUser();
                if (args.Contains(WindowsStartup.GuardArgument))
                    return startup is { IsLauncher: true } ? startup.RunPortableGuard() : 1;
                if (startup is { IsLauncher: true }) return 0;
#if BIRDBLOB_STARTUP_LOGIN_QA
                StartupLoginQa.Record(args);
#endif
                Velopack.VelopackApp.Build().SetAutoApplyOnStartup(false)
                    .OnBeforeUninstallFastCallback(_ => WindowsStartup.RemoveOnUninstall()).Run();
            }
#if BIRDBLOB_UPDATE_QA
            if (args.Select(a => Value(a, "update-smoke")).FirstOrDefault(a => a is not null) is { } smoke)
                return UpdateSmoke.Run(smoke, args);
#endif
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Select(a => Value(a, "caret-smoke")).FirstOrDefault(a => a is not null) is { } smokeWindow)
            {
                if (diagnostics is null || !long.TryParse(smokeWindow, out var handle) || handle <= 0)
                    throw new ArgumentException("--caret-smoke requires a test window handle and --diagnostics-dir.");
                return PreviewContext.TestCaretDesktop(diagnostics, (nint)handle, args.Contains("--caret-smoke-stationary"));
            }
            if (args.Contains("--self-test"))
            {
                if (diagnostics is null) throw new ArgumentException("--self-test requires --diagnostics-dir.");
                SelfTests.Run(diagnostics);
                return 0;
            }
            if (args.Contains("--sparrow-review"))
            {
                if (diagnostics is null) throw new ArgumentException("--sparrow-review requires --diagnostics-dir.");
                SparrowReview.Render(Path.Combine(diagnostics, "frames"));
                return 0;
            }
            var directory = ProfileDirectory(diagnostics);
#if BIRDBLOB_STARTUP_LOGIN_QA
            if (diagnostics is null) directory = Path.Combine(StartupLoginQa.Root, "profile");
#endif
#if BIRDBLOB_UPDATE_QA
            if (diagnostics is null) directory = WindowsUpdates.TestPath("BIRDBLOB_UPDATE_QA_PROFILE");
#endif
            var scope = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(directory.ToUpperInvariant())));
            using var mutex = new Mutex(true, "Local\\Birdblob.NativePreview." + scope, out var first);
            if (!first)
            {
                if (!args.Contains("--restart-wait")) return 2;
                try { if (!mutex.WaitOne(TimeSpan.FromSeconds(12))) return 2; }
                catch (AbandonedMutexException) { /* The previous owner exited as expected. */ }
            }

            var save = new SaveFile(directory, SparrowPreview && diagnostics is null, writeEnabled: restart is null);
            if (diagnostics is not null || restart is not null)
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            try
            {
                if (diagnostics is null && LocalReminderPreview.Enabled && !File.Exists(save.Pathname))
                    save.Write(LocalReminderPreview.SeedProfile());
                var data = restart is null ? save.LoadForStartup(FlockLimitUpgradeDialog.Select) : save.Load();
                if (data is null) return 0;
                using var context = new PreviewContext(save, diagnostics, args, data);
                restart?.OnIdle(save);
#if BIRDBLOB_STARTUP_LOGIN_QA
                StartupLoginQa.RecordReadyOnIdle();
#endif
                Application.Run(context);
                return 0;
            }
            finally { mutex.ReleaseMutex(); }
        }
        catch (Exception error)
        {
            if (diagnostics is not null) File.WriteAllText(Path.Combine(diagnostics, "error.txt"), error.ToString());
            else if (ready is null) MessageBox.Show(error.Message, "Birdblob Native Preview", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }

    internal static string? Value(string arg, string option)
    {
        var prefix = "--" + option + "=";
        return arg.StartsWith(prefix, StringComparison.Ordinal) ? arg[prefix.Length..] : null;
    }
}
