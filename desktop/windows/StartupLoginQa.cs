using System.Diagnostics;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Birdblob.Windows;

internal static class StartupLoginQa
{
#if BIRDBLOB_STARTUP_LOGIN_QA
    internal static bool SuppressUpdates => true;
    internal static bool IsTestAccount
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return identity.Name.Equals($@"{Environment.MachineName}\BirdblobStartupQA", StringComparison.OrdinalIgnoreCase);
        }
    }
    internal static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BirdblobStartupLoginQA");
    private static string? eventPath;

    internal static void Record(string[] args)
    {
        using var whoami = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "whoami.exe"), "/logonid")
        {
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        }) ?? throw new IOException("Cannot read the test logon ID.");
        var logonId = whoami.StandardOutput.ReadToEnd().Trim();
        if (!whoami.WaitForExit(5000) || whoami.ExitCode != 0 || !Regex.IsMatch(logonId, @"^S-1-5-5-\d+-\d+$"))
            throw new IOException("Cannot read the test logon ID.");
        var folder = Path.Combine(Root, "launches", logonId);
        Directory.CreateDirectory(folder);
        eventPath = Path.Combine(folder, Guid.NewGuid().ToString("N"));
        File.WriteAllText(eventPath + ".tmp", JsonSerializer.Serialize(new
        {
            path = Environment.ProcessPath, args, pid = Environment.ProcessId, utc = DateTime.UtcNow,
        }));
        File.Move(eventPath + ".tmp", eventPath + ".json");
    }

    internal static void RecordReadyOnIdle()
    {
        if (eventPath is null) return;
        Application.Idle += OnIdle;
        void OnIdle(object? sender, EventArgs e)
        {
            Application.Idle -= OnIdle;
            File.WriteAllText(eventPath + ".ready", "");
        }
    }
#else
    internal static bool SuppressUpdates => false;
#endif
}
