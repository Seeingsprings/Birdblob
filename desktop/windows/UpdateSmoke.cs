#if BIRDBLOB_UPDATE_QA
using System.Text.Json;
using Velopack.Exceptions;

namespace Birdblob.Windows;

// Invoked only by the update QA scripts; excluded from regular installers and ZIP builds.
internal static class UpdateSmoke
{
    internal static int Run(string action, string[] args)
    {
        var report = args.Select(a => Program.Value(a, "report")).First(a => a is not null)!;
        try
        {
            var manager = WindowsUpdates.Open();
            if (action is "portable-check" or "portable-apply" or "portable-startup")
            {
                Require(manager is null, "The local portable update must not use the installer.");
                var executable = Environment.ProcessPath!;
                if (action == "portable-startup")
                {
                    var startup = WindowsStartup.ForCurrentUser() ?? throw new InvalidOperationException("Missing QA startup key.");
                    var selected = startup.Read();
                    Require(WindowsStartup.Same(selected, WindowsStartup.Current()) && selected?.IsAvailable == true,
                        "The verified portable update did not preserve the startup choice.");
                }
                else
                {
                    var result = PortableUpdates.CheckAsync(WindowsUpdates.BuildVersion, CancellationToken.None).GetAwaiter().GetResult();
                    var update = result.Update ?? throw new InvalidOperationException("Local manifest did not offer an update.");
                    if (action == "portable-apply")
                    {
                        using var staged = PortableUpdateApply.StageAsync(executable, update, null, CancellationToken.None)
                            .GetAwaiter().GetResult();
                        staged.Start(executable, update, english: true);
                    }
                }
                Write(WindowsUpdates.BuildVersion);
                return 0;
            }
            if (action == "portable")
            {
                Require(manager is null, "An unpacked EXE must not use an update source.");
                Write(WindowsUpdates.BuildVersion);
                return 0;
            }
            if (action is "startup-enable" or "startup-disable")
            {
                var startup = WindowsStartup.ForCurrentUser() ?? throw new InvalidOperationException("Missing startup QA id.");
                var target = WindowsStartup.Current() ?? throw new InvalidOperationException("Missing startup executable.");
                Require(target.Installed == (manager is not null), "Incorrect startup edition.");
                var expected = startup.Read();
                var next = action == "startup-enable" ? target : null;
                Require(startup.TryChange(expected, next) && WindowsStartup.Same(startup.Read(), next), "Startup did not change.");
                Write(WindowsUpdates.BuildVersion);
                return 0;
            }
            if (manager is null) throw new InvalidOperationException("QA build must be installed.");
            var storage = new SaveFile(WindowsUpdates.TestPath("BIRDBLOB_UPDATE_QA_PROFILE"));
            switch (action)
            {
                case "installed-reminder":
                    Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    PreviewContext.TestInstalledUpdateNotice(Path.Combine(Path.GetDirectoryName(report)!, "installed-reminder-profile"), manager, Require);
                    break;
                case "seed":
                    storage.Write(SaveFile.Parse("""
                        {"version":2,"settings":{"birds":["crow","crow"],"autoCheckUpdates":false},
                         "profiles":[{"id":"bird1","nickname":"小墨","perch":{"x":0.3,"y":0.5}},{"id":"bird2","nickname":"亮亮"}],
                         "collection":["button"]}
                        """));
                    break;
                case "inspect":
                case "verify":
                    var saved = storage.Load();
                    Require(saved["profiles"]![0]!["nickname"]!.GetValue<string>() == "小墨" &&
                        saved["profiles"]![1]!["nickname"]!.GetValue<string>() == "亮亮" &&
                        SaveFile.Point(saved["profiles"]![0]!.AsObject(), "perch") == new PointF(0.3f, 0.5f) &&
                        saved["collection"]![0]!.GetValue<string>() == "button" &&
                        !SaveFile.Read(saved["settings"]!.AsObject(), "autoCheckUpdates", true), "The user data changed.");
                    break;
                case "none":
                    Require(manager.CheckAsync().GetAwaiter().GetResult() is null, "Unexpected update offered.");
                    break;
                case "check":
                case "corrupt":
                case "stage":
                case "save-fails":
                case "install":
                    var update = manager.CheckAsync().GetAwaiter().GetResult()
                        ?? throw new InvalidOperationException("No newer release found.");
                    if (action == "check") break;
                    try { manager.DownloadAsync(update, _ => { }, CancellationToken.None).GetAwaiter().GetResult(); }
                    catch (ChecksumFailedException) when (action == "corrupt") { break; }
                    Require(action != "corrupt", "An invalid update was accepted.");
                    if (action == "stage") break;
                    if (action == "save-fails")
                    {
                        Require(!manager.ApplyAfterSave(update, () =>
                        {
                            try { new SaveFile(storage.Pathname).Write(storage.Load()); return true; }
                            catch (IOException) { return false; }
                        }), "The updater accepted a failed save.");
                        break;
                    }
                    Require(manager.ApplyAfterSave(update, () => { storage.Write(storage.Load()); return true; },
                        ["--update-smoke=verify", "--report=" + report]), "Apply was not started.");
                    return 0; // The new executable writes the report after the updater restarts it.
                default: throw new ArgumentException("Unknown update test.", nameof(action));
            }
            Write(manager.Version);
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(report, JsonSerializer.Serialize(new { error = error.ToString(), action }));
            return 1;
        }

        void Write(string version) => File.WriteAllText(report, JsonSerializer.Serialize(new { version, action }));
    }

    private static void Require(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
    }
}
#endif
