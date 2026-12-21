using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;
using Microsoft.Win32;
using Velopack.Locators;

namespace Birdblob.Windows;

internal sealed class WindowsStartup(string keyPath, string launcherDirectory, string? launcherSource = null)
{
    private const string Entry = "Birdblob";
    private const string InstalledArgument = " --startup=installed";
    internal const string GuardArgument = "--startup-guard";
    private string LauncherPath => Path.Combine(launcherDirectory, "Birdblob.Startup.exe");
    internal bool IsLauncher => StringComparer.OrdinalIgnoreCase.Equals(Environment.ProcessPath, LauncherPath);
    private string LauncherCommand => $"\"{LauncherPath}\" {GuardArgument}";
    private string SelectionPath => Path.Combine(launcherDirectory, "selection.json");

    internal sealed record Target(string Executable, bool Installed, string? FileIdentity = null)
    {
        internal bool IsAvailable => File.Exists(Executable) &&
            (Installed || FileIdentity is not null && FileIdentity == Identify(Executable));
    }

    internal static WindowsStartup? ForCurrentUser()
    {
#if BIRDBLOB_UPDATE_QA
        // Packaged QA builds exercise the same behavior outside Windows' real startup key.
        if (!Guid.TryParseExact(Environment.GetEnvironmentVariable("BIRDBLOB_UPDATE_QA_STARTUP"), "N", out var id))
            return null;
        return new($@"Software\Birdblob\StartupTest-{id:N}",
            Path.Combine(WindowsUpdates.TestPath("BIRDBLOB_UPDATE_QA_PROFILE"), "startup-launcher"));
#else
        return new(@"Software\Microsoft\Windows\CurrentVersion\Run",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Birdblob Startup"));
#endif
    }

    internal static Target? Current()
    {
        var installed = VelopackLocator.IsCurrentSet &&
            VelopackLocator.Current is { IsPortable: false, CurrentlyInstalledVersion: not null };
        return Environment.ProcessPath is { } path &&
            !Path.GetFileName(path).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase)
            ? new(path, installed, installed ? null : Identify(path)) : null;
    }

    internal Target? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        return Read(key);
    }

    private Target? Read(RegistryKey? key)
    {
        if (key?.GetValue(Entry, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string command)
            return null;
        if (StringComparer.OrdinalIgnoreCase.Equals(command, LauncherCommand)) return ReadSelection();
        const string suffix = InstalledArgument;
        if (command.Length <= suffix.Length + 2 || !command.EndsWith(suffix, StringComparison.Ordinal) ||
            command[0] != '"' || command[^(suffix.Length + 1)] != '"') return null;
        var path = command[1..^(suffix.Length + 1)];
        return Path.IsPathFullyQualified(path) && !path.Contains('"') ? new(path, Installed: true) : null;
    }

    internal static bool Same(Target? a, Target? b) => a is null || b is null ? a is null && b is null :
        a.Installed == b.Installed && a.FileIdentity == b.FileIdentity &&
        StringComparer.OrdinalIgnoreCase.Equals(a.Executable, b.Executable);

    internal bool TryChange(Target? expected, Target? next)
    {
        if (next is not null)
        {
            if (!Path.IsPathFullyQualified(next.Executable) || next.Executable.Contains('"') || !next.IsAvailable)
                throw new IOException("Birdblob startup requires an identifiable executable.");
            if ((next.Installed ? InstalledCommand(next) : LauncherCommand).Length > 260)
                throw new PathTooLongException("Birdblob's path is too long for the Windows startup entry.");
        }

        return WithLock(() =>
        {
            using var existing = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
            if (!Same(expected, Read(existing))) return false;
            var raw = existing?.GetValue(Entry);
            var ownLauncher = raw is string value && StringComparer.OrdinalIgnoreCase.Equals(value, LauncherCommand);
            if (Same(expected, next) && !(next is null && ownLauncher)) return true;
            if (expected is null && raw is not null && !ownLauncher)
                throw new IOException("A startup entry with this name is already in use.");
            if (next is not null && !next.Installed)
            {
                using var source = OpenExecutable(next.Executable);
                if (Identify(source) != next.FileIdentity) throw new IOException("Birdblob moved while registering startup.");
                Directory.CreateDirectory(launcherDirectory);
                if (!File.Exists(LauncherPath))
                    CommitFile(LauncherPath, temp => File.Copy(launcherSource ?? next.Executable, temp));
                CommitFile(SelectionPath, temp => File.WriteAllText(temp, JsonSerializer.Serialize(next)));
                if (ownLauncher) return true;
            }
            if (next is null)
                existing?.DeleteValue(Entry, throwOnMissingValue: false);
            else
            {
                using var key = Registry.CurrentUser.CreateSubKey(keyPath);
                key.SetValue(Entry, next.Installed ? InstalledCommand(next) : LauncherCommand, RegistryValueKind.String);
            }
            if (ownLauncher)
            {
                DeleteQuietly(SelectionPath);
                DeleteQuietly(LauncherPath);
            }
            return true;
        });
    }

    internal int RunPortableGuard()
    {
        try
        {
            DispatchPortable(executable =>
            {
                using var process = Process.Start(new ProcessStartInfo(executable, "--startup=portable")
                {
                    WorkingDirectory = Path.GetDirectoryName(executable)!,
                });
            });
            return 0;
        }
        catch (Exception error) when (IsStorageError(error) || error is System.ComponentModel.Win32Exception)
        {
            Trace.WriteLine(error);
            return 1;
        }
    }

    internal bool DispatchPortable(Action<string> launch) => WithLock(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
        if (key?.GetValue(Entry) is not string command ||
            !StringComparer.OrdinalIgnoreCase.Equals(command, LauncherCommand)) return false;
        if (ReadSelection() is { } selected)
        {
            using var executable = OpenIfPresent(selected.Executable);
            if (executable is not null && Identify(executable) == selected.FileIdentity)
            {
                launch(selected.Executable);
                return true;
            }
        }
        // Invalidate the choice rather than retrying a stale path at subsequent sign-ins.
        key.DeleteValue(Entry, throwOnMissingValue: false);
        DeleteQuietly(SelectionPath);
        return false;
    });

    private Target? ReadSelection()
    {
        try
        {
            var selected = JsonSerializer.Deserialize<Target>(File.ReadAllText(SelectionPath));
            return selected is { Installed: false, FileIdentity: not null, Executable: not null } &&
                Path.IsPathFullyQualified(selected.Executable) && !selected.Executable.Contains('"') &&
                !StringComparer.OrdinalIgnoreCase.Equals(selected.Executable, LauncherPath) ? selected : null;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return null;
        }
    }

    private static string InstalledCommand(Target target) => $"\"{target.Executable}\"{InstalledArgument}";

    private static void CommitFile(string path, Action<string> write)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { write(temp); File.Move(temp, path, overwrite: true); }
        finally { DeleteQuietly(temp); }
    }

    private static void DeleteQuietly(string path)
    {
        try { File.Delete(path); }
        catch (Exception error) when (IsStorageError(error)) { Trace.WriteLine(error); }
    }

    private static T WithLock<T>(Func<T> action)
    {
        using var mutex = new Mutex(false, @"Local\Birdblob.Startup");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(2)))
                throw new IOException("Birdblob startup settings are in use.");
        }
        catch (AbandonedMutexException) { /* WaitOne acquired the mutex. */ }
        try { return action(); }
        finally { mutex.ReleaseMutex(); }
    }

    internal static string? Identify(string path)
    {
        try
        {
            using var file = OpenIfPresent(path);
            return file is null ? null : Identify(file);
        }
        catch (Exception error) when (IsStorageError(error)) { return null; }
    }

    private static FileStream OpenExecutable(string path) => File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);

    private static FileStream? OpenIfPresent(string path)
    {
        try { return OpenExecutable(path); }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException or DriveNotFoundException)
        {
            return null;
        }
    }

    private static string? Identify(FileStream file)
    {
        // Open by handle and keep it open through Process.Start so the path cannot be replaced in between.
        if (!GetFileInformationByHandleEx(file.SafeFileHandle, 18 /* FileIdInfo */, out var id,
                (uint)Marshal.SizeOf<FileId>()) || (id.Low == 0 && id.High == 0)) return null;
        return FormattableString.Invariant(
            $"{id.Volume:x16}{id.High:x16}{id.Low:x16}:{file.Length}:{File.GetLastWriteTimeUtc(file.SafeFileHandle).Ticks}");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FileId { public ulong Volume, Low, High; }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandleEx(SafeFileHandle file, int informationClass,
        out FileId information, uint size);

    internal static bool IsStorageError(Exception error) =>
        error is IOException or UnauthorizedAccessException or SecurityException;

    internal static void RemoveOnUninstall()
    {
        if (ForCurrentUser() is not { } startup || Environment.ProcessPath is not { } path) return;
        try { startup.TryChange(new(path, Installed: true), null); }
        catch (Exception error) when (IsStorageError(error)) { Trace.WriteLine(error); }
    }
}
