using Microsoft.Win32;

namespace Birdblob.Windows;

internal static class WindowsStartupTests
{
    internal static void Run(string output, Action<bool, string> check)
    {
        var keyPath = $@"Software\Birdblob\StartupTest-{Guid.NewGuid():N}";
        var launcher = Path.Combine(output, "startup-test", "launcher");
        var storage = new WindowsStartup(keyPath, launcher);
        try
        {
            var portable = CreateTarget("portable \u4fbf\u643a", installed: false);
            var installed = CreateTarget("installed/current", installed: true);
            check(storage.Read() is null, "Startup defaults to off.");
            using (var key = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                const string other = "\"C:\\Some Existing App\\App.exe\"";
                key.SetValue("Birdblob", other);
                try
                {
                    storage.TryChange(null, portable);
                    check(false, "An unrelated startup command was replaced.");
                }
                catch (IOException) { check(Equals(key.GetValue("Birdblob"), other), "A same-name command is preserved."); }
                key.DeleteValue("Birdblob");
            }
            check(storage.TryChange(null, portable) && WindowsStartup.Same(storage.Read(), portable),
                "Portable startup round trips paths with spaces and Unicode.");
            using (var key = Registry.CurrentUser.OpenSubKey(keyPath))
                check(Equals(key?.GetValue("Birdblob"), $"\"{Path.Combine(launcher, "Birdblob.Startup.exe")}\" --startup-guard"),
                    "The registry launches the fixed guard, not the portable path.");
            string? launched = null;
            check(storage.DispatchPortable(path => launched = path) && launched == portable.Executable,
                "The guard dispatches the original portable executable.");
            var moved = portable.Executable + ".moved";
            File.Move(portable.Executable, moved);
            File.Copy(moved, portable.Executable);
            File.SetLastWriteTimeUtc(portable.Executable, File.GetLastWriteTimeUtc(moved));
            check(!portable.IsAvailable && !storage.DispatchPortable(_ => check(false, "Replacement launched.")) &&
                storage.Read() is null, "A byte-identical replacement does not launch and clears the selection.");
            File.Move(moved, portable.Executable, overwrite: true);
            check(!storage.DispatchPortable(_ => check(false, "Restored file launched without reselecting.")),
                "Putting the original back does not re-enable a cleared selection.");
            check(storage.TryChange(null, portable), "The user can reselect the restored portable copy.");
            File.Move(portable.Executable, moved);
            check(!storage.DispatchPortable(_ => check(false, "Missing target dispatched.")) && storage.Read() is null,
                "A missing original clears its startup registration.");
            File.Move(moved, portable.Executable);
            check(storage.TryChange(null, portable), "The user can reselect a moved portable copy.");
            check(!storage.TryChange(installed, null) && WindowsStartup.Same(storage.Read(), portable),
                "Uninstalling another copy preserves portable startup.");
            check(storage.TryChange(portable, installed) && WindowsStartup.Same(storage.Read(), installed),
                "Explicit switching replaces the old registration.");
            check(!storage.TryChange(portable, null), "A stale settings window cannot clear a newer selection.");
            File.Delete(portable.Executable);
            try
            {
                storage.TryChange(installed, portable);
                check(false, "A missing startup target was accepted.");
            }
            catch (IOException) { check(WindowsStartup.Same(storage.Read(), installed), "Failed selection preserves the previous target."); }
            File.Delete(installed.Executable);
            check(WindowsStartup.Same(storage.Read(), installed) && !File.Exists(storage.Read()!.Executable),
                "A moved target stays identifiable without a fallback.");
            check(storage.TryChange(installed, null) && storage.Read() is null, "Disabling removes the selected registration.");
        }
        finally { Registry.CurrentUser.DeleteSubKey(keyPath, throwOnMissingSubKey: false); }

        WindowsStartup.Target CreateTarget(string name, bool installed)
        {
            var folder = Path.Combine(output, "startup-test", name);
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "Birdblob.NativePreview.exe");
            File.WriteAllText(path, "");
            return new(path, installed, installed ? null : WindowsStartup.Identify(path));
        }
    }
}
